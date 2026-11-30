import { describe, expect, it } from 'vitest'
import { destinoSeguro } from '../src/router/destino'

describe('destinoSeguro', () => {
  it('acepta rutas internas de la aplicación', () => {
    expect(destinoSeguro('/consultas/3')).toBe('/consultas/3')
  })

  it.each(['https://sitio-malicioso.example', '//sitio-malicioso.example', '/\\sitio-malicioso.example', 'javascript:alert(1)', undefined, ['/consultas']])(
    'rechaza el destino %s',
    (destino) => {
      expect(destinoSeguro(destino)).toBeNull()
    }
  )
})
