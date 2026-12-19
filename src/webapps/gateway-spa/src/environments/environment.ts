export const environment = {
  production: false,
  oidc: {
    authority: 'http://localhost:5100',
    clientId: 'blogopedia-gateway-spa',
    scope: 'openid profile email roles permissions blogopedia.api offline_access',
    callbackPath: '/auth/callback',
  },
  identity: {
    accountManagePath: '/admin/account/manage',
  },
  gatewayBaseUrl: '/api/v1',
};
