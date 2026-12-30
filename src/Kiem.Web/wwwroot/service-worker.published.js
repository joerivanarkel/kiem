// Published site: cache the app so it opens and works without internet.
self.importScripts('./service-worker-assets.js');
self.addEventListener('install', event => event.waitUntil(onInstall()));
self.addEventListener('activate', event => event.waitUntil(onActivate()));
self.addEventListener('fetch', event => event.respondWith(onFetch(event)));

const cachePrefix = 'kiem-offline-';
const cacheName = cachePrefix + self.assetsManifest.version;
const include = [/\.dll$/, /\.wasm$/, /\.html$/, /\.js$/, /\.json$/, /\.css$/, /\.ttf$/, /\.png$/, /\.svg$/, /\.dat$/, /\.webmanifest$/];
// Resolve against the worker's own folder, so it also works under /<repository>/ on GitHub Pages.
const baseUrl = new URL('./', self.location);
const urls = self.assetsManifest.assets.map(asset => new URL(asset.url, baseUrl).href);

async function onInstall() {
  const requests = self.assetsManifest.assets
    .filter(asset => include.some(p => p.test(asset.url)) && asset.url !== 'service-worker.js')
    // index.html is edited after the build (base href for GitHub Pages), so it's fetched without an integrity check.
    .map(asset => new Request(asset.url, { integrity: asset.url.endsWith('.html') ? '' : asset.hash, cache: 'no-cache' }));
  await caches.open(cacheName).then(cache => cache.addAll(requests));
}

async function onActivate() {
  const keys = await caches.keys();
  await Promise.all(keys.filter(k => k.startsWith(cachePrefix) && k !== cacheName).map(k => caches.delete(k)));
}

async function onFetch(event) {
  if (event.request.method !== 'GET') return fetch(event.request);
  // Every page (such as habit/3) is served by index.html.
  const page = event.request.mode === 'navigate' && !urls.includes(event.request.url);
  const cache = await caches.open(cacheName);
  return await cache.match(page ? 'index.html' : event.request) || fetch(event.request);
}
