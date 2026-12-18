import net from 'node:net'
const cmd = process.argv.slice(2).join(' ')
if (!/^(show stat|set server (api|web)\/app0[12] state (drain|ready|maint))$/.test(cmd)) process.exit(2)
let texto=''
const c=net.connect(9999,'127.0.0.1',()=>c.write(cmd+'\n'))
c.setTimeout(3000,()=>c.destroy(new Error('Tempo esgotado')))
c.on('data',b=>texto+=b)
c.on('end',()=>{
  if (cmd==='show stat') {
    const linhas=texto.trim().split('\n')
    const h=linhas.shift().slice(2).split(',')
    for (const l of linhas) {
      const a=l.split(',')
      if (a[1]?.startsWith('app')) console.log(a[0],a[1],...['status','scur','stot'].map(k=>a[h.indexOf(k)]))
    }
  } else if(texto.trim()) {console.error(texto);process.exitCode=1}
})
