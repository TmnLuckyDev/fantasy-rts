// Runs in a fresh Playwright page context. Read Unity's durable snapshots so a
// visible loader or splash screen cannot count as a running match.
export async function readWebMatch() {
  const databases = await indexedDB.databases();
  if (!databases.some(database => database.name === '/idbfs')) return null;

  const db = await new Promise((resolve, reject) => {
    const request = indexedDB.open('/idbfs');
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });

  function readSnapshot(text, start) {
    let depth = 0;
    let inString = false;
    let escaped = false;
    for (let i = start; i < text.length; i += 1) {
      const character = text[i];
      if (inString) {
        if (escaped) escaped = false;
        else if (character === '\\') escaped = true;
        else if (character === '"') inString = false;
        continue;
      }
      if (character === '"') inString = true;
      else if (character === '{') depth += 1;
      else if (character === '}' && --depth === 0) {
        try {
          const candidate = JSON.parse(text.slice(start, i + 1));
          return Number.isInteger(candidate.tick) && Array.isArray(candidate.units) ? candidate : null;
        } catch {
          return null;
        }
      }
    }
    return null;
  }

  try {
    if (!db.objectStoreNames.contains('FILE_DATA')) return null;
    const records = await new Promise((resolve, reject) => {
      const request = db.transaction('FILE_DATA').objectStore('FILE_DATA').getAll();
      request.onsuccess = () => resolve(request.result);
      request.onerror = () => reject(request.error);
    });

    let latest = null;
    for (const record of records) {
      if (!record.contents) continue;
      const text = new TextDecoder().decode(record.contents);
      for (const marker of text.matchAll(/\{"revision":\d+,"tick":\d+/g)) {
        const snapshot = readSnapshot(text, marker.index);
        if (snapshot && snapshot.tick > 0 && (!latest || snapshot.tick > latest.tick)) latest = snapshot;
      }
    }
    return latest;
  } finally {
    db.close();
  }
}
