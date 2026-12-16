import { mkdir, readFile, writeFile } from 'node:fs/promises'

const url = process.env.MYMEETINGS_OPENAPI_URL ?? 'http://127.0.0.1:5003/swagger/v1/swagger.json'
const output = new URL('../contracts/mymeetings.openapi.json', import.meta.url)
const operations = new Set([
  'getCsrf', 'signIn', 'signOut', 'registerUser', 'confirmRegistration',
  'getAuthenticatedUser', 'getAuthenticatedUserPermissions', 'getCountries',
  'getMeetingGroups', 'getMeetingGroup', 'getMyProposals', 'submitProposal',
  'getProposalsForReview', 'approveProposal',
])

const response = await fetch(url, { signal: AbortSignal.timeout(15_000) })
if (!response.ok) throw new Error(`Swagger returned HTTP ${response.status}`)
const source = await response.json()
const paths = {}
for (const [path, methods] of Object.entries(source.paths)) {
  for (const [method, operation] of Object.entries(methods)) {
    if (!operations.delete(operation.operationId)) continue
    paths[path] ??= {}
    paths[path][method] = operation
  }
}
if (operations.size) throw new Error(`Missing MyMeetings operations: ${[...operations].join(', ')}`)

const schemas = {}
function includeReferences(value) {
  if (!value || typeof value !== 'object') return
  const prefix = '#/components/schemas/'
  if (typeof value.$ref === 'string' && value.$ref.startsWith(prefix)) {
    const name = value.$ref.slice(prefix.length)
    if (!Object.hasOwn(schemas, name)) {
      if (!Object.hasOwn(source.components.schemas, name)) throw new Error(`Missing schema ${name}`)
      schemas[name] = source.components.schemas[name]
      includeReferences(schemas[name])
    }
  }
  for (const nested of Object.values(value)) includeReferences(nested)
}
includeReferences(paths)
const json = JSON.stringify({
  openapi: source.openapi,
  info: { title: 'MyMeetings Web API', version: source.info.version },
  paths,
  components: { schemas },
}, null, 2) + '\n'
if (process.argv.includes('--check')) {
  if (await readFile(output, 'utf8') !== json) throw new Error('The committed OpenAPI contract is out of date.')
} else {
  await mkdir(new URL('.', output), { recursive: true })
  await writeFile(output, json)
}
