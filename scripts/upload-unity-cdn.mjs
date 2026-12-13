#!/usr/bin/env node
/**
 * 《墨字防线》全渠道唯一共享 CDN 增量上传脚本（微信 + 抖音 共享同一套 COS 桶与目录前缀）
 *
 * 严格遵循「One Game = One CDN」工作室标准：
 * - 统一桶：726f-rosa-env-d7grf78r5dbd37323-1414200063 (ap-shanghai)
 * - 统一前缀：black-rosa/StreamingAssets/
 * - 自动扫描：
 *     1. 微信首包 wechat-minigame/webgl/{md5}.webgl.data.unityweb.bin.{br,txt}（按 wechat-minigame/minigame/game.js 的 DATA_FILE_MD5 定位）
 *     2. 抖音首包 douyin-minigame/webgl/{md5}.webgl.data.unityweb.bin.{br,txt}（按 douyin-minigame/[tt-minigame/]game.js 的 DATA_FILE_MD5 定位）
 *     3. Library/CdnOut/StreamingAssets/ 下的高清大图与音乐（若存在）
 * - 增量上传：HEAD 校验 Content-Length 一致即跳过；上传后执行 HEAD + 公网 CDN Range GET 字节一致校验；不删除云端旧版本文件。
 *
 * 用法：
 *   node scripts/upload-unity-cdn.mjs [--dry-run] [--pin-wx]
 */
import crypto from 'node:crypto';
import fs from 'node:fs';
import https from 'node:https';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const ROOT = path.resolve(__dirname, '..');

const AUTH_PATH = path.join(os.homedir(), '.config', '.cloudbase', 'auth.json');
const ENV_ID = 'rosa-env-d7grf78r5dbd37323';
const REGION = 'ap-shanghai';
const BUCKET = '726f-rosa-env-d7grf78r5dbd37323-1414200063';
const COS_HOST = `${BUCKET}.cos.${REGION}.myqcloud.com`;
const KEY_PREFIX = 'black-rosa/StreamingAssets/';
const PUBLIC_BASE = `https://${BUCKET}.tcb.qcloud.la/${KEY_PREFIX}`;

function parseArgs(argv) {
  return {
    dryRun: argv.includes('--dry-run'),
    pinWx: argv.includes('--pin-wx'),
    wxOnly: argv.includes('--wx-only'),
    dyOnly: argv.includes('--dy-only'),
  };
}

function getMacHash() {
  const ifaces = os.networkInterfaces();
  let mac = '00:00:00:00:00:00';
  for (const list of Object.values(ifaces)) {
    if (!list) continue;
    const hit = list.find((x) => !x.internal && x.mac && x.mac !== '00:00:00:00:00:00');
    if (hit) {
      mac = hit.mac.toLowerCase();
      break;
    }
  }
  return crypto.createHash('md5').update(mac).digest('hex');
}

function httpsRequest(urlStr, { method = 'GET', headers = {}, body = null, timeoutMs = 120000 } = {}) {
  return new Promise((resolve, reject) => {
    const u = new URL(urlStr);
    const req = https.request(
      {
        hostname: u.hostname,
        port: u.port || 443,
        path: u.pathname + u.search,
        method,
        headers,
        timeout: timeoutMs,
        // 显式直连腾讯云域名，绕过本机 HTTP(S)_PROXY
        agent: new https.Agent({ keepAlive: false }),
      },
      (res) => {
        const chunks = [];
        res.on('data', (c) => chunks.push(c));
        res.on('end', () => {
          resolve({
            status: res.statusCode || 0,
            headers: res.headers || {},
            body: Buffer.concat(chunks),
          });
        });
      },
    );
    req.on('error', reject);
    req.on('timeout', () => req.destroy(new Error(`timeout (${timeoutMs}ms) ${method} ${urlStr}`)));
    if (body) req.write(body);
    req.end();
  });
}

async function loadAuth() {
  if (!fs.existsSync(AUTH_PATH)) {
    throw new Error(`未找到 CloudBase 登录凭证: ${AUTH_PATH}，请先登录 CloudBase`);
  }
  const data = JSON.parse(fs.readFileSync(AUTH_PATH, 'utf-8'));
  let cred = data.credential;
  const now = Date.now();
  if (!cred || (cred.tmpExpired || 0) - now < 5 * 60 * 1000) {
    const bodyStr = JSON.stringify({
      tmpSecretId: cred.tmpSecretId,
      tmpSecretKey: cred.tmpSecretKey,
      tmpToken: cred.tmpToken,
      tmpExpired: cred.tmpExpired,
      expired: cred.expired,
      authTime: cred.authTime,
      refreshToken: cred.refreshToken,
      uin: cred.uin,
      hash: getMacHash(),
      envId: ENV_ID,
    });
    const res = await httpsRequest('https://iaas.cloud.tencent.com/tcb_refresh', {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'Content-Length': String(Buffer.byteLength(bodyStr)),
      },
      body: Buffer.from(bodyStr, 'utf-8'),
      timeoutMs: 20000,
    });
    if (res.status < 200 || res.status >= 300) {
      throw new Error(`云登录刷新失败 HTTP ${res.status}: ${res.body.toString('utf-8').slice(0, 200)}`);
    }
    const payload = JSON.parse(res.body.toString('utf-8'));
    if ((payload.code !== 0 && payload.code != null) || !payload.data) {
      throw new Error('云登录刷新失败，请重新登录 CloudBase 后再试');
    }
    cred = { ...cred, ...payload.data };
    data.credential = cred;
    const tmp = `${AUTH_PATH}.tmp`;
    fs.writeFileSync(tmp, JSON.stringify(data, null, 2) + '\n', 'utf-8');
    fs.renameSync(tmp, AUTH_PATH);
  }
  return cred;
}

function encodeUriPart(val) {
  return encodeURIComponent(String(val)).replace(/[!'()*]/g, (c) => `%${c.charCodeAt(0).toString(16).toUpperCase()}`);
}

function signCos(secretId, secretKey, method, uri, headers) {
  const now = Math.floor(Date.now() / 1000);
  const keyTime = `${now};${now + 3600}`;
  const signKey = crypto.createHmac('sha1', secretKey).update(keyTime).digest('hex');
  const keys = Object.keys(headers).sort();
  const headerList = keys.join(';');
  const httpHeaders = keys.map((k) => `${k}=${encodeUriPart(headers[k])}`).join('&');
  const httpString = `${method.toLowerCase()}\n${uri}\n\n${httpHeaders}\n`;
  const sha1Http = crypto.createHash('sha1').update(httpString).digest('hex');
  const stringToSign = `sha1\n${keyTime}\n${sha1Http}\n`;
  const signature = crypto.createHmac('sha1', signKey).update(stringToSign).digest('hex');
  return (
    `q-sign-algorithm=sha1&q-ak=${secretId}` +
    `&q-sign-time=${keyTime}&q-key-time=${keyTime}` +
    `&q-header-list=${headerList}&q-url-param-list=&q-signature=${signature}`
  );
}

function contentTypeOf(filePath) {
  const ext = path.extname(filePath).toLowerCase();
  if (ext === '.png') return 'image/png';
  if (ext === '.jpg' || ext === '.jpeg') return 'image/jpeg';
  if (ext === '.mp3') return 'audio/mpeg';
  if (ext === '.json') return 'application/json';
  if (ext === '.txt') return 'text/plain';
  return 'application/octet-stream';
}

async function cosRequest(method, key, cred, body = null, contentType = null) {
  const uri = '/' + key.split('/').map((seg) => encodeURIComponent(seg)).join('/');
  const signHeaders = {
    host: COS_HOST,
    'x-cos-security-token': cred.tmpToken,
  };
  const reqHeaders = {
    Host: COS_HOST,
    'x-cos-security-token': cred.tmpToken,
  };
  if (body != null) {
    signHeaders['content-length'] = String(body.length);
    signHeaders['content-type'] = contentType || 'application/octet-stream';
    reqHeaders['Content-Length'] = signHeaders['content-length'];
    reqHeaders['Content-Type'] = signHeaders['content-type'];
  }
  reqHeaders.Authorization = signCos(cred.tmpSecretId, cred.tmpSecretKey, method, uri, signHeaders);
  return httpsRequest(`https://${COS_HOST}${uri}`, { method, headers: reqHeaders, body });
}

function pinWxDataCdnIfPresent() {
  const gjs = path.join(ROOT, 'wechat-minigame', 'minigame', 'game.js');
  if (!fs.existsSync(gjs)) return;
  const text = fs.readFileSync(gjs, 'utf-8');
  const needle = 'GameGlobal.DATA_CDN = managerConfig.DATA_CDN;';
  if (text.includes(needle)) return;
  const old = 'GameGlobal.managerConfig = managerConfig;\n';
  if (!text.includes(old)) return;
  const pin = `${old}// 启动中段会用 GameGlobal.DATA_CDN 回写配置。这里先钉住，避免被写成空地址。\n${needle}\n`;
  fs.writeFileSync(gjs, text.replace(old, pin), 'utf-8');
}

function collectFirstPackage(gameJsPath, searchDirs, label) {
  if (!fs.existsSync(gameJsPath)) return [];
  const js = fs.readFileSync(gameJsPath, 'utf-8');
  const md5Match = js.match(/DATA_FILE_MD5\s*:\s*['"]([a-fA-F0-9]{6,64})['"]/);
  if (!md5Match) return [];
  const md5 = md5Match[1];
  const found = [];
  for (const dir of searchDirs) {
    if (!fs.existsSync(dir)) continue;
    for (const name of fs.readdirSync(dir)) {
      if (!name.includes(md5)) continue;
      if (!/\.(webgl\.data\.unityweb\.bin\.(br|txt)|data\.unityweb(\.br|\.txt)?|data\.br)$/.test(name)) continue;
      const full = path.join(dir, name);
      if (fs.statSync(full).isFile()) {
        found.push({ localPath: full, key: `${KEY_PREFIX}${name}`, publicUrl: `${PUBLIC_BASE}${name}`, label });
      }
    }
  }
  return found;
}

function collectDirRecursive(rootDir, label) {
  const out = [];
  if (!fs.existsSync(rootDir)) return out;
  const walk = (cur, relPrefix = '') => {
    for (const ent of fs.readdirSync(cur, { withFileTypes: true })) {
      if (ent.name.startsWith('.')) continue;
      const full = path.join(cur, ent.name);
      const rel = relPrefix ? `${relPrefix}/${ent.name}` : ent.name;
      if (ent.isDirectory()) walk(full, rel);
      else if (ent.isFile()) {
        out.push({
          localPath: full,
          key: `${KEY_PREFIX}${rel}`,
          publicUrl: `${PUBLIC_BASE}${rel}`,
          label,
        });
      }
    }
  };
  walk(rootDir);
  return out;
}

async function main() {
  const args = parseArgs(process.argv.slice(2));
  if (args.pinWx || !args.dyOnly) {
    pinWxDataCdnIfPresent();
  }

  const items = [];
  if (!args.dyOnly) {
    items.push(
      ...collectFirstPackage(
        path.join(ROOT, 'wechat-minigame', 'minigame', 'game.js'),
        [path.join(ROOT, 'wechat-minigame', 'webgl'), path.join(ROOT, 'wechat-minigame', 'minigame')],
        'wx-data',
      ),
    );
  }
  if (!args.wxOnly) {
    const dyJsCandidates = [
      path.join(ROOT, 'douyin-minigame', 'tt-minigame', 'game.js'),
      path.join(ROOT, 'douyin-minigame', 'game.js'),
    ];
    const dyJs = dyJsCandidates.find((p) => fs.existsSync(p));
    if (dyJs) {
      items.push(
        ...collectFirstPackage(
          dyJs,
          [
            path.join(ROOT, 'douyin-minigame', 'webgl'),
            path.join(ROOT, 'douyin-minigame'),
            path.join(ROOT, 'douyin-minigame', 'tt-minigame'),
          ],
          'dy-data',
        ),
      );
    }
  }

  // 若本地跑过 cdn_build.py 生成了 Library/CdnOut/StreamingAssets，一并增量同步
  if (!args.pinWx) {
    items.push(...collectDirRecursive(path.join(ROOT, 'Library', 'CdnOut', 'StreamingAssets'), 'cdn-art'));
  }

  // 按 COS key 去重
  const uniqueMap = new Map();
  for (const it of items) {
    if (!uniqueMap.has(it.key)) uniqueMap.set(it.key, it);
  }
  const tasks = [...uniqueMap.values()];

  console.log(`=== 统一共享 CDN 同步 (${PUBLIC_BASE}) ===`);
  console.log(`  扫描到 ${tasks.length} 个候选资源${args.dryRun ? ' [DRY-RUN]' : ''}`);
  if (tasks.length === 0) {
    console.log('  ℹ️  未发现待上传首包或 CdnOut 资源（请确认已完成微信或抖音导出）');
    return;
  }

  const cred = await loadAuth();
  let uploaded = 0;
  let skipped = 0;

  for (const item of tasks) {
    const stat = fs.statSync(item.localPath);
    const head = await cosRequest('HEAD', item.key, cred);
    const remoteLen = Number(head.headers['content-length'] || -1);
    if (head.status === 200 && remoteLen === stat.size) {
      skipped++;
      console.log(`  [SKIP] (${item.label}) ${path.basename(item.key)} (${(stat.size / 1048576).toFixed(2)} MB 已存在)`);
      continue;
    }
    if (head.status !== 200 && head.status !== 404) {
      throw new Error(`检查云端文件失败 HTTP ${head.status}: ${item.key} ${head.body.toString('utf-8').slice(0, 160)}`);
    }
    if (args.dryRun) {
      uploaded++;
      console.log(`  [NEED] (${item.label}) ${item.key} (${(stat.size / 1048576).toFixed(2)} MB)`);
      continue;
    }

    console.log(`  [PUT ] (${item.label}) ${item.key} (${(stat.size / 1048576).toFixed(2)} MB) ...`);
    const buf = fs.readFileSync(item.localPath);
    const put = await cosRequest('PUT', item.key, cred, buf, contentTypeOf(item.localPath));
    if (put.status !== 200 && put.status !== 201) {
      throw new Error(`上传失败 HTTP ${put.status}: ${item.key} ${put.body.toString('utf-8').slice(0, 200)}`);
    }

    // 校验 COS HEAD 体积 + 公网 CDN 匿名可读与首 16 字节一致
    const checkHead = await cosRequest('HEAD', item.key, cred);
    const checkLen = Number(checkHead.headers['content-length'] || -1);
    if (checkHead.status !== 200 || checkLen !== buf.length) {
      throw new Error(`上传后 COS 校验失败 HTTP ${checkHead.status}, len=${checkLen} != ${buf.length}`);
    }
    const pub = await httpsRequest(item.publicUrl, {
      method: 'GET',
      headers: { Range: 'bytes=0-15' },
      timeoutMs: 30000,
    });
    if ((pub.status !== 200 && pub.status !== 206) || !pub.body.subarray(0, Math.min(16, buf.length)).equals(buf.subarray(0, Math.min(16, buf.length)))) {
      throw new Error(`公网 CDN 校验失败 HTTP ${pub.status}: ${item.publicUrl}`);
    }
    uploaded++;
    console.log(`  [ OK ] HTTP 200 验证通过: ${item.publicUrl}`);
  }

  console.log(`✅ 统一共享 CDN 完成：新增/更新 ${uploaded} 个，跳过 ${skipped} 个。`);
}

main().catch((err) => {
  console.error(`❌ [upload-unity-cdn] ${err?.message || err}`);
  process.exit(1);
});
