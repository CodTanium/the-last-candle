// Book ch. 19 (Error Handling)
// Throw anywhere: throw new HttpError(404, 'No such hero'). Express 5 also catches errors of async functions.
import config from '../config.js';

export class HttpError extends Error {
  constructor(status, message, fields) {
    super(message);
    this.status = status;
    this.expose = true; // the text is written for the visitor
    this.fields = fields; // { email: 'This is not an email address.' }
  }
}

export const notFound = (req) => { throw new HttpError(404, 'There is nothing here.'); };

// FOUR arguments: that is how Express knows it is an error handler. It is the last app.use().
export function errorHandler(err, req, res, next) {
  if (res.headersSent) return next(err);
  const status = err.status >= 400 && err.status < 600 ? err.status : 500;
  if (status === 500) console.error(err); // the whole error stays on the server ...
  let message = err.expose && status < 500 ? err.message : status < 500 ? 'The server does not understand this.' : 'Something went wrong. It is not your fault.'; // ... the visitor gets a short text
  if (err.type === 'entity.too.large') message = 'Too big.';
  res.status(status).json({ error: message, ...(err.fields && { fields: err.fields }), ...(!config.production && status === 500 && { dev: err.message }) });
}
