import { execFileSync } from 'node:child_process'

// O SHA vem do repositório oficial. A Railway só confirma a implantação.
export function readerRevision(run = execFileSync) {
  const output = run('git', [
    'ls-remote', '--exit-code', '--refs', 'https://github.com/caranguejo-mg/tucanuvem.git', 'refs/heads/main',
  ], {
    encoding:'utf8', timeout:15000, maxBuffer:4096,
    env:{...process.env, GIT_TERMINAL_PROMPT:'0'},
  })
  const match = /^([0-9a-f]{40})\trefs\/heads\/main\n?$/.exec(output)
  if (!match || /^0+$/.test(match[1])) throw new Error('A main do leitor não retornou um commit válido')
  return match[1]
}

if (import.meta.main) console.log(readerRevision())
