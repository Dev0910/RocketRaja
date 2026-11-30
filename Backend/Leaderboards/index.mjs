import { onRequest } from 'firebase-functions/v2/https';
import { defineBoolean, defineString } from 'firebase-functions/params';
import { logger } from 'firebase-functions';
import { getApps, initializeApp } from 'firebase-admin/app';
import { getAuth } from 'firebase-admin/auth';
import { getAppCheck } from 'firebase-admin/app-check';
import { getFirestore } from 'firebase-admin/firestore';
import { createLeaderboardHandler } from './http-handler.mjs';
import { FirestoreLeaderboardStore } from './firestore-store.mjs';
import { LeaderboardService } from './service.mjs';

const enabled = defineBoolean('LEADERBOARD_ENABLED', { default: false });
const region = defineString('LEADERBOARD_REGION');
const serviceAccount = defineString('LEADERBOARD_SERVICE_ACCOUNT');
const appId = defineString('LEADERBOARD_FIREBASE_APP_ID');
let handler;

export const leaderboardApi = onRequest({
  region, serviceAccount, invoker: 'public', cors: false, timeoutSeconds: 25,
  minInstances: 0, maxInstances: 3, concurrency: 40,
}, (request, response) => {
  if (!enabled.value()) return response.status(503).json({ error: 'service-unavailable' });
  if (!handler) {
    const allowedAppId = appId.value();
    if (!/^1:\d+:android:[\da-f]+$/i.test(allowedAppId))
      return response.status(503).json({ error: 'service-unavailable' });
    const app = getApps()[0] ?? initializeApp();
    const store = new FirestoreLeaderboardStore(getFirestore(app));
    handler = createLeaderboardHandler({
      service: new LeaderboardService(store), allowedAppId,
      verifyIdToken: token => getAuth(app).verifyIdToken(token, true),
      verifyAppCheck: token => getAppCheck(app).verifyToken(token),
      allow: (uid, route, limit) => store.allow(uid, route, limit),
      report: (route, error) => logger.error('Leaderboard operation unavailable', { route, code: error?.code }),
    });
  }
  return handler(request, response);
});
