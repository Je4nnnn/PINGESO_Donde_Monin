// Adaptador local fiel de Cloudflare D1 sobre node:sqlite (Node 24+) + puente HTTP loopback para pruebas locales.
// NO expone red publica: solo escucha en 127.0.0.1.

import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { DatabaseSync } from 'node:sqlite';
import { fileURLToPath } from 'node:url';
import worker from './src/worker.js';

const __dirname = path.dirname(fileURLToPath(import.meta.url));

class LocalD1Statement {
  constructor(db, sql, params = []) {
    this.db = db;
    this.sql = sql;
    this.params = params;
  }
  bind(...params) {
    return new LocalD1Statement(this.db, this.sql, params);
  }
  async first() {
    const row = this.db.prepare(this.sql).get(...this.params);
    return row === undefined ? null : { ...row };
  }
  async all() {
    const rows = this.db.prepare(this.sql).all(...this.params).map(r => ({ ...r }));
    return { success: true, results: rows };
  }
  async run() {
    const info = this.db.prepare(this.sql).run(...this.params);
    return { success: true, meta: { changes: info.changes, last_row_id: info.lastInsertRowid } };
  }
}

export class LocalD1Database {
  constructor(dbFilePath) {
    this.db = new DatabaseSync(dbFilePath);
    this.db.exec('PRAGMA foreign_keys = ON');
    this.db.exec('PRAGMA busy_timeout = 5000');
  }
  execSchema() {
    const sql = fs.readFileSync(path.join(__dirname, 'schema.sql'), 'utf8');
    this.db.exec(sql);
  }
  prepare(sql) {
    return new LocalD1Statement(this.db, sql);
  }
  async batch(statements) {
    this.db.exec('BEGIN IMMEDIATE');
    try {
      const results = [];
      for (const st of statements) {
        const info = st.db.prepare(st.sql).run(...st.params);
        results.push({ success: true, meta: { changes: info.changes } });
      }
      this.db.exec('COMMIT');
      return results;
    } catch (err) {
      try { this.db.exec('ROLLBACK'); } catch { }
      throw err;
    }
  }
  close() {
    this.db.close();
  }
}

export function startLocalWorkerServer({ dbPath, bootstrapSecret, port = 0 }) {
  const d1 = new LocalD1Database(dbPath);
  d1.execSchema();
  const env = { DB: d1, BOOTSTRAP_SECRET: bootstrapSecret };

  const server = http.createServer(async (req, res) => {
    try {
      const chunks = [];
      for await (const chunk of req) chunks.push(chunk);
      const bodyBuf = Buffer.concat(chunks);
      const url = `http://127.0.0.1:${server.address().port}${req.url}`;
      const headers = new Headers();
      for (const [k, v] of Object.entries(req.headers)) {
        if (Array.isArray(v)) headers.set(k, v.join(', '));
        else if (v !== undefined) headers.set(k, v);
      }
      const method = req.method || 'GET';
      const webReq = new Request(url, {
        method,
        headers,
        body: (method === 'GET' || method === 'HEAD') ? undefined : bodyBuf
      });
      const webRes = await worker.fetch(webReq, env);
      res.statusCode = webRes.status;
      webRes.headers.forEach((val, key) => res.setHeader(key, val));
      const out = Buffer.from(await webRes.arrayBuffer());
      res.end(out);
    } catch (err) {
      res.statusCode = 500;
      res.setHeader('Content-Type', 'application/json');
      res.end(JSON.stringify({ code: 'HARNESS_ERROR', detail: String(err.message || err) }));
    }
  });

  return new Promise((resolve, reject) => {
    server.on('error', reject);
    server.listen(port, '127.0.0.1', () => {
      resolve({
        port: server.address().port,
        close: () => new Promise(r => server.close(() => { d1.close(); r(); }))
      });
    });
  });
}

// Modo CLI para pruebas E2E desde Python
if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const args = process.argv.slice(2);
  let dbPath = ':memory:', secret = '', port = 0;
  for (let i = 0; i < args.length; i++) {
    if (args[i] === '--db') dbPath = args[++i];
    else if (args[i] === '--secret') secret = args[++i];
    else if (args[i] === '--port') port = Number(args[++i]);
  }
  startLocalWorkerServer({ dbPath, bootstrapSecret: secret, port }).then(srv => {
    console.log('READY_PORT=' + srv.port);
    const stop = async () => { await srv.close(); process.exit(0); };
    process.on('SIGINT', stop);
    process.on('SIGTERM', stop);
  }).catch(err => {
    console.error(err);
    process.exit(1);
  });
}
