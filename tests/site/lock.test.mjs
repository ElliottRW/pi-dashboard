import test from "node:test";
import assert from "node:assert/strict";
import { keyFrom, recall, remember, forget, unlock } from "../../docs/js/lock.js";
import { lock } from "./locker.mjs";

function fakeStorage() {
  const items = new Map();
  return { getItem: k => items.get(k) ?? null, setItem: (k, v) => items.set(k, v), removeItem: k => items.delete(k) };
}

test("The right password opens a snapshot and a wrong one doesn't", async () => {
  const box = await lock("four random words", { temperature: 47.2 });
  assert.deepEqual(await unlock(await keyFrom("four random words", box), box), { temperature: 47.2 });
  await assert.rejects(async () => unlock(await keyFrom("wrong", box), box));
});

test("A remembered key opens the snapshot without the password, until it's forgotten", async () => {
  const [box, storage] = [await lock("four random words", "hello"), fakeStorage()];
  assert.equal(await recall(storage), null);
  await remember(storage, await keyFrom("four random words", box));
  assert.equal(await unlock(await recall(storage), box), "hello");
  forget(storage);
  assert.equal(await recall(storage), null);
});
