import * as oidc from 'openid-client'
import { chromium } from 'playwright-core'
import { createHash, X509Certificate } from 'node:crypto'
import { readFileSync } from 'node:fs'

const redirect = 'http://127.0.0.1:7541/volta'
const issuer = new URL('https://issuer:8443/realms/arquivo')
const cert = new X509Certificate(readFileSync('/exchange/issuer.crt'))
const key = cert.publicKey.export({ type: 'spki', format: 'der' })
const pin = createHash('sha256').update(key).digest('base64')

export function launch() {
  return chromium.launch({ executablePath: '/usr/bin/chromium',
    args: ['--ignore-certificate-errors-spki-list=' + pin] })
}

export async function login(browser, name) {
  const config = await oidc.discovery(issuer, 'balcao', {
    token_endpoint_auth_method: 'none'
  }, oidc.None())
  const verifier = oidc.randomPKCECodeVerifier()
  const state = oidc.randomState()
  const nonce = oidc.randomNonce()
  const url = oidc.buildAuthorizationUrl(config, {
    response_type: 'code', redirect_uri: redirect,
    scope: 'openid arquivo.ler arquivo.editar', state, nonce,
    code_challenge_method: 'S256',
    code_challenge: await oidc.calculatePKCECodeChallenge(verifier)
  })
  const page = await browser.newPage()
  page.setDefaultTimeout(12000)
  try {
    await page.route(redirect + '?*', route => route.fulfill({ body: 'Recebido' }))
    await page.goto(url.href)
    await page.locator('#username').fill(name)
    await page.locator('#password').fill(readFileSync('/exchange/' + name, 'utf8'))
    await page.locator('#kc-login').click()
    await page.waitForURL(redirect + '?*')
    const tokens = await oidc.authorizationCodeGrant(config, new URL(page.url()), {
      pkceCodeVerifier: verifier, expectedState: state, expectedNonce: nonce,
      idTokenExpected: true
    })
    if (!tokens.claims()?.sub || !tokens.access_token) throw new Error()
    return { access: tokens.access_token, identity: tokens.id_token }
  } finally {
    await page.close()
  }
}
