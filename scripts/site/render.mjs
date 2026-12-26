const escapeHtml = (s) => String(s).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);

export const languageOf = (rule) => rule.id.split('/')[0];

export function renderIndex(template, rules) {
  const counts = {};
  for (const r of rules) counts[languageOf(r)] = (counts[languageOf(r)] ?? 0) + 1;
  return template
    .replaceAll('{{ruleCount}}', String(rules.length))
    .replace(/\{\{count:(\w+)\}\}/g, (_, lang) => {
      if (!(lang in counts)) throw new Error(`No rules for language "${lang}"`);
      return String(counts[lang]);
    });
}

const LANGUAGES = { csharp: 'C#', typescript: 'TypeScript / JavaScript', java: 'Java', go: 'Go', html: 'HTML', css: 'CSS', secret: 'Secrets' };
const SEVERITIES = ['Critical', 'High', 'Medium', 'Low', 'Info'];

export function renderRules(rules) {
  const langs = [...new Set(rules.map(languageOf))];
  const row = (r) => `        <tr data-lang="${escapeHtml(languageOf(r))}" data-sev="${r.severity}" data-text="${escapeHtml((r.id + ' ' + r.name + ' ' + r.description + ' ' + (r.group ?? '')).toLowerCase())}">
          <td><strong>${escapeHtml(r.name)}</strong><br><code>${escapeHtml(r.id)}</code></td>
          <td>${escapeHtml(LANGUAGES[languageOf(r)] ?? languageOf(r))}${r.group ? `<br><span class="sub" style="margin:0">${escapeHtml(r.group)}</span>` : ''}</td>
          <td><span class="sev ${r.severity}">${r.severity}</span></td>
          <td class="d">${escapeHtml(r.description)}${r.helpUri ? ` <a href="${escapeHtml(r.helpUri)}" rel="noopener">Background</a>` : ''}</td>
        </tr>`;
  return `<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>Rules reference · Lydius</title>
  <meta name="description" content="All ${rules.length} built-in Lydius rules for C#, TypeScript, JavaScript, Java, Go, HTML, CSS and secrets.">
  <link rel="icon" href="img/favicon.svg" type="image/svg+xml">
  <link rel="stylesheet" href="style.css">
</head>
<body>
<header class="site">
  <div class="wrap">
    <a class="brand" href="./" aria-label="Lydius home"><img src="img/favicon.svg" alt="" width="28" height="28">Lydius</a>
    <nav class="main" aria-label="Main"><a href="./#features">Features</a><a href="./#quick-start">Quick start</a><a href="https://github.com/carlescs/lydius">GitHub</a></nav>
  </div>
</header>
<main>
<section>
  <div class="wrap">
    <h1 style="margin:0 0 .5rem">Rules reference</h1>
    <p class="sub">All ${rules.length} built-in rules, generated from the plugin sources at build time. Severity is the default; a finding may override it, and rule selection is per project. <a href="rules.json">rules.json</a></p>
    <div class="filters">
      <input id="q" type="search" placeholder="Filter by name, id or description" aria-label="Filter rules">
      <select id="lang" aria-label="Language"><option value="">All languages</option>${langs.map((l) => `<option value="${l}">${escapeHtml(LANGUAGES[l] ?? l)}</option>`).join('')}</select>
      <select id="sev" aria-label="Severity"><option value="">All severities</option>${SEVERITIES.map((s) => `<option>${s}</option>`).join('')}</select>
    </div>
    <p id="count" class="sub" role="status" aria-live="polite"></p>
    <table class="rules">
      <thead><tr><th>Rule</th><th>Language</th><th>Severity</th><th>What it finds</th></tr></thead>
      <tbody>
${rules.map(row).join('\n')}
      </tbody>
    </table>
  </div>
</section>
</main>
<footer><div class="wrap"><span>Lydius, self-hosted code quality and security.</span><span><a href="./">Home</a></span></div></footer>
<script>
  const rows = [...document.querySelectorAll('tbody tr')];
  const q = document.getElementById('q'), lang = document.getElementById('lang'), sev = document.getElementById('sev'), count = document.getElementById('count');
  function apply() {
    const text = q.value.trim().toLowerCase();
    let shown = 0;
    for (const r of rows) {
      const ok = (!text || r.dataset.text.includes(text)) && (!lang.value || r.dataset.lang === lang.value) && (!sev.value || r.dataset.sev === sev.value);
      r.hidden = !ok;
      if (ok) shown++;
    }
    count.textContent = shown + ' of ' + rows.length + ' rules';
  }
  for (const el of [q, lang, sev]) el.addEventListener('input', apply);
  apply();
</script>
</body>
</html>
`;
}
