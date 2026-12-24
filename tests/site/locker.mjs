import { webcrypto as crypto } from "node:crypto";
import { gzipSync } from "node:zlib";

const b64 = bytes => Buffer.from(bytes).toString("base64");

/** Locks something the way the Pi does. */
export async function lock(password, contents, iter = 1000) {
  const [salt, iv] = [crypto.getRandomValues(new Uint8Array(16)), crypto.getRandomValues(new Uint8Array(12))];
  const base = await crypto.subtle.importKey("raw", Buffer.from(password), "PBKDF2", false, ["deriveKey"]);
  const key = await crypto.subtle.deriveKey({ name: "PBKDF2", hash: "SHA-256", salt, iterations: iter }, base, { name: "AES-GCM", length: 256 }, false, ["encrypt"]);
  const ct = await crypto.subtle.encrypt({ name: "AES-GCM", iv }, key, gzipSync(JSON.stringify(contents)));
  return { salt: b64(salt), iter, iv: b64(iv), ct: b64(ct) };
}
