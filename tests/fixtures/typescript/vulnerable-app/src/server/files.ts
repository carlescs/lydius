import fs from 'node:fs';
import path from 'node:path';
import https from 'node:https';
import type { Request, Response } from 'express';
import type { Pool } from 'pg';

export async function findUser(db: Pool, req: Request) {
  return db.query(`SELECT * FROM users WHERE name = '${req.query.name}'`);
}

// Safe: the value is a parameter.
export async function findUserSafely(db: Pool, req: Request) {
  return db.query('SELECT * FROM users WHERE name = $1', [req.query.name]);
}

export function readUpload(req: Request, res: Response) {
  res.send(fs.readFileSync(path.join('uploads', req.params.name)));
}

// Safe: only the file name is kept.
export function readUploadSafely(req: Request, res: Response) {
  res.send(fs.readFileSync(path.join('uploads', path.basename(req.params.name))));
}

export const insecureAgent = new https.Agent({ rejectUnauthorized: false });

// Safe: validation stays on.
export const agent = new https.Agent({ rejectUnauthorized: true });
