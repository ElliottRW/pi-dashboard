// Opens what the Pi locked. All of it happens in this browser: the password never leaves it.

const REMEMBERED = "pi-status-key";
const AES = { name: "AES-GCM", length: 256 };

const bytes = text => Uint8Array.from(atob(text), c => c.charCodeAt(0));

/** Turns the password into the key for a locked snapshot. Slow on purpose, to make guessing slow. */
export async function keyFrom(password, { salt, iter }) {
  const base = await crypto.subtle.importKey("raw", new TextEncoder().encode(password), "PBKDF2", false, ["deriveKey"]);
  return crypto.subtle.deriveKey({ name: "PBKDF2", hash: "SHA-256", salt: bytes(salt), iterations: iter }, base, AES, true, ["decrypt"]);
}

/** Opens a snapshot. Fails if the key is wrong or the file was changed. */
export async function unlock(key, { iv, ct }) {
  const squashed = await crypto.subtle.decrypt({ name: "AES-GCM", iv: bytes(iv) }, key, bytes(ct));
  return new Response(new Blob([squashed]).stream().pipeThrough(new DecompressionStream("gzip"))).json();
}

/** Keeps the key, not the password, on this device. */
export async function remember(storage, key) {
  storage.setItem(REMEMBERED, JSON.stringify(await crypto.subtle.exportKey("jwk", key)));
}

/** The key kept on this device, or null. */
export async function recall(storage) {
  const saved = storage.getItem(REMEMBERED);
  return saved && crypto.subtle.importKey("jwk", JSON.parse(saved), AES, true, ["decrypt"]);
}

/** Locks this device out again. */
export const forget = storage => storage.removeItem(REMEMBERED);
