import { LeaderboardError } from './service.mjs';

const routes = {
  '/join': { method: 'join', fields: ['membership', 'name', 'score'], limit: 5 },
  '/sync': { method: 'sync', fields: ['membership', 'score'], limit: 10 },
  '/read': { method: 'read', fields: ['membership', 'board'], limit: 24 },
  '/leave': { method: 'leave', fields: ['membership'], limit: 5 },
};

export function createLeaderboardHandler({ service, verifyIdToken, verifyAppCheck, allowedAppId, allow, report }) {
  return async (request, response) => {
    const reply = (status, body) => response.status(status).json(body);
    response.set('Cache-Control', 'no-store');
    const route = Object.hasOwn(routes, request.path) ? routes[request.path] : null;
    if (!route) return reply(404, { error: 'unknown-route' });
    if (request.method !== 'POST') return reply(405, { error: 'method-not-allowed' });
    const input = request.body;
    if (!request.is('application/json') || request.rawBody?.length > 2048 || !input ||
        typeof input !== 'object' || Array.isArray(input) || Object.keys(input).length !== route.fields.length ||
        route.fields.some(field => !Object.hasOwn(input, field))) return reply(400, { error: 'invalid-request' });

    const token = /^Bearer ([^\s]+)$/.exec(request.get('Authorization') ?? '')?.[1];
    const appToken = request.get('X-Firebase-AppCheck');
    if (!token || !appToken) return reply(401, { error: 'authentication-required' });
    let auth, app;
    try {
      [auth, app] = await Promise.all([verifyIdToken(token), verifyAppCheck(appToken)]);
    } catch {
      return reply(401, { error: 'authentication-required' });
    }
    if (!auth.uid || auth.firebase?.sign_in_provider !== 'anonymous' || app.appId !== allowedAppId)
      return reply(403, { error: 'identity-not-allowed' });

    try {
      if (!await allow(auth.uid, route.method, route.limit)) return reply(429, { error: 'rate-limited' });
      const result = await service[route.method](auth.uid, input);
      return reply(200, result);
    } catch (error) {
      if (error instanceof LeaderboardError) return reply(error.status, { error: error.message });
      report(route.method, error);
      return reply(503, { error: 'service-unavailable' });
    }
  };
}
