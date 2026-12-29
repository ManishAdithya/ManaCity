// Summarize a completed tour. All percentile lows use the mean duration of the
// slowest fraction of frames, as in Trace.cs, not a single percentile sample.
import { readFileSync, writeFileSync } from 'node:fs'
const [base, minutes] = process.argv.slice(2)
const read = ext => readFileSync(base + ext, 'utf8').trim().split(/\r?\n/)
const log = read('.log')
const frames = read('.csv').slice(1).map(row => {
  const [time, ms, cpu, render, gpu, , gc, , , x, z, note] = row.split(',')
  return { t:+time, ms:+ms, cpu:+cpu, render:+render, gpu:+gpu, gc:+gc, x:+x, z:+z, note }
})
const memory = read('.memory.csv').slice(1).map(row => {
  const [minute, seconds, ws, dedicated, shared] = row.split(',').map(Number)
  const mib = n => Math.round(n / 1048576)
  return { minute, seconds, workingMiB:mib(ws), gpuMiB:mib(dedicated), sharedMiB:mib(shared) }
})
const info = log.filter(l => l.includes('HR TOUR sample '))
const valid = frames.at(-1)?.t >= 60*minutes && log.some(l => l.includes('HR TOUR finished')) &&
  info.length === +minutes+1 && info.every(l => l.includes('size 1920x1080 quality 2')) &&
  memory.length === +minutes+1 && memory.every(r => r.workingMiB > 0 && r.gpuMiB + r.sharedMiB > 0)
const round = n => Math.round(n*100)/100
function summary(rows) {
  const sorted = rows.map(f => f.ms).sort((a,b) => b-a)
  const rate = part => {
    const tail = sorted.slice(0, Math.ceil(sorted.length * part))
    return round(1000*tail.length / tail.reduce((a,b) => a+b,0))
  }
  let metres = 0, still = 0, stopped = 0
  for (let k=1; k<rows.length; k++) {
    const f=rows[k], last=rows[k-1]
    const distance = Math.hypot(f.x-last.x,f.z-last.z)
    metres += distance
    still = distance<.001 ? still+f.ms : 0
    stopped = Math.max(stopped,still)
  }
  const result = { frames:rows.length, fps:rate(1), low1:rate(.01), low01:rate(.001),
    metres:Math.round(metres), longestStill:round(stopped/1000), worst:sorted[0] }
  for (const limit of [25,33,50]) {
    const spikes = sorted.filter(ms => ms>limit)
    result['over'+limit] = spikes.length
    result['meanOver'+limit] = spikes.length ? round(spikes.reduce((a,b) => a+b,0)/spikes.length) : 0
  }
  return result
}
const byMinute = memory.slice(1).map(({minute, ...sample}) => ({ minute,
  ...summary(frames.filter(f => f.t>=60*(minute-1) && (f.t<60*minute || minute===+minutes))), ...sample }))
const spikes = frames.filter(f => f.ms>25).sort((a,b) => b.ms-a.ms)
const spikeLines = spikes.map(f => [f.t,f.ms,f.cpu,f.render,f.gpu,f.gc,f.x,f.z,f.note?.trim() || 'unknown'].join(','))
const report = { valid, ...summary(frames), memory, byMinute, samples:info, visits:log.filter(l => /HR TOUR (start|entered)/.test(l)) }
writeFileSync(base+'.spikes.csv',['seconds,ms,cpu,render,gpu,gc,x,z,cost',...spikeLines].join('\n')+'\n')
writeFileSync(base+'.json',JSON.stringify(report,null,2)+'\n')
console.log(base, summary(frames))
console.table(byMinute)
console.log('Worst frames',spikeLines.slice(0,5))
if (!valid) throw new Error('Incomplete tour, memory samples or wrong display settings')
