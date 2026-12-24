import { execFileSync } from 'node:child_process'
import { mkdtempSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

const repo = 'https://github.com/amsterdan-dev/tucanuvem.git'

// O SHA vem do repositório oficial. A Railway só confirma a implantação.
export function readerRevision(run = execFileSync) {
  const output = run('git', [
    'ls-remote', '--exit-code', '--refs', repo, 'refs/heads/main',
  ], {
    encoding:'utf8', timeout:15000, maxBuffer:4096,
    env:{...process.env, GIT_TERMINAL_PROMPT:'0'},
  })
  const match = /^([0-9a-f]{40})\trefs\/heads\/main\n?$/.exec(output)
  if (!match || /^0+$/.test(match[1])) throw new Error('A main do leitor não retornou um commit válido')
  return match[1]
}

// Só busque o histórico quando a Railway pulou um push. Compare as árvores
// completas sem checkout. O job privilegiado continua preso ao SHA implantado.
export function deliveryReader(deployed, main = readerRevision(), run = execFileSync) {
  if (![deployed, main].every(id => typeof id === 'string' && /^[a-f0-9]{40}$/.test(id) && !/^0+$/.test(id))) {
    throw new Error('Revisão inválida do leitor')
  }
  if (main === deployed) return main
  const cwd = mkdtempSync(join(tmpdir(), 'leitor-revisao-'))
  const git = (...args) => run('git', args, {
    cwd, stdio:'pipe', timeout:30000, env:{...process.env, GIT_TERMINAL_PROMPT:'0'},
  })
  try {
    git('init', '--bare', '--quiet')
    git('fetch', '--no-tags', '--filter=blob:none', repo, main)
    git('merge-base', '--is-ancestor', deployed, main)
    // Mesmas exceções dos Watch Paths em tucanuvem/.railway/railway.ts.
    git('diff', '--quiet', '--no-renames', '--no-ext-diff', '--no-textconv', deployed, main, '--',
      ':(top,glob,exclude)docs/**', ':(top,glob,exclude)tests/**',
      ':(top,glob,exclude)*.md', ':(top,glob,exclude).agents/skills/*/SKILL.md')
    return deployed
  } catch {
    throw new Error('Não foi possível confirmar a equivalência com a main do leitor. Confira o deploy na Railway e a conexão com o GitHub.')
  } finally {
    rmSync(cwd, {recursive:true, force:true})
  }
}

if (import.meta.main) console.log(readerRevision())
