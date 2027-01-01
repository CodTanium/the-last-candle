// Book ch. 30 (Security) - how often one address may knock
import { rateLimit } from 'express-rate-limit';
import config from '../config.js';

const answer = { standardHeaders: 'draft-8', legacyHeaders: false, message: { error: 'Too many tries. Wait a little.' } };
export const loginLimit = () => rateLimit({ ...answer, windowMs: 15 * 60_000, limit: config.loginTries, skipSuccessfulRequests: true });
// The same account from MANY addresses: after 60 wrong passwords in an hour this name rests. The answer is the same for a name that does not exist.
export const nameLimit = () => rateLimit({ ...answer, windowMs: 60 * 60_000, limit: config.nameTries, skipSuccessfulRequests: true, keyGenerator: (req) => `name ${String(req.body?.login ?? '').slice(0, 200).trim().toLowerCase()}` });
export const accountLimit = () => rateLimit({ ...answer, windowMs: 60 * 60_000, limit: config.newAccounts });
export const apiLimit = () => rateLimit({ ...answer, windowMs: 60_000, limit: 300 });
