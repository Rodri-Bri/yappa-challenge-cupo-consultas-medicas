export const destinoSeguro = (destino) =>
  typeof destino === 'string' && destino.startsWith('/') && !destino.startsWith('//') && !destino.includes('\\')
    ? destino
    : null
