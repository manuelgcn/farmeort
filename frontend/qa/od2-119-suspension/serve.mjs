// Servidor estático loopback del build de QA, sin endpoints ni acceso a bases de datos.
import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { resolve, extname, sep } from 'node:path';

const root = resolve('.angular/od2-119-suspension/browser');
const types = {
  '.js': 'text/javascript',
  '.css': 'text/css',
  '.html': 'text/html',
  '.png': 'image/png',
  '.ico': 'image/x-icon',
};
createServer(async (request, response) => {
  const pathname = decodeURIComponent(new URL(request.url, 'http://localhost').pathname);
  const file = resolve(root, `.${pathname}`);
  if (!file.startsWith(root + sep) && file !== root) {
    response.writeHead(403).end();
    return;
  }
  try {
    const target = extname(file) ? file : resolve(root, 'index.html');
    const body = await readFile(target);
    response
      .writeHead(200, {
        'Content-Type': types[extname(target)] ?? 'application/octet-stream',
        'Cache-Control': 'no-store',
      })
      .end(body);
  } catch {
    response.writeHead(404).end();
  }
}).listen(4219, '127.0.0.1', () =>
  console.log('QA119 fixtures en http://127.0.0.1:4219; sin backend.'),
);
