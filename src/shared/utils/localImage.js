/**
 * Image src for a local file path. The installed app's page runs on file://, which
 * loads local paths as-is; the dev page (http://localhost) cannot, so in
 * `npm run dev` the file is served by the dev server instead (see vite.config.js).
 * @param {string} path Windows/POSIX path or file:// URL
 * @returns {string}
 */
export function localImageSrc(path) {
    if (!path || import.meta.env.MODE !== 'development' || /^(https?|data|blob):/i.test(path)) {
        return path;
    }
    const clean = path
        .replace(/\\/g, '/')
        .replace(/^file:\/\//i, '')
        .replace(/^\/([A-Za-z]:)/, '$1');
    return `/@local-image?path=${encodeURIComponent(clean)}`;
}
