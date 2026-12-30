// Book ch. 12.2 (logger) - one line for each request, after the answer went out. Never a body: it can hold a password.
export function log(req, res, next) {
  const start = performance.now();
  res.on('finish', () => console.log(`${req.method} ${req.originalUrl.split('?')[0].replace(/[\r\n]/g, '')} ${res.statusCode} ${(performance.now() - start).toFixed(0)} ms`));
  next();
}
