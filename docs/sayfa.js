// Filmleri oynatır ve sürüm bilgisini surum.json'dan okur. Betik çalışmazsa filmlerin yerinde ilk kareleri durur,
// düğmeler de HTML'deki adreste, GitHub'daki son sürüm sayfasında kalır.
"use strict";

const RELEASES = "https://github.com/tariktunc/estergon/releases/";
const all = (query) => document.querySelectorAll(query);

// --- Filmler: yalnız ekranda görünürken oynar. Hareket istemeyen ya da veri tasarrufu açık olan ziyaretçide düğmeye basılmadan inmez.
const quiet = matchMedia("(prefers-reduced-motion: reduce)").matches || navigator.connection?.saveData === true;
const upright = matchMedia("(max-aspect-ratio: 4/5)"); // film.py'deki TALL ile aynı

for (const box of all("[data-film]")) {
  const film = document.createElement("video");
  Object.assign(film, { muted: true, loop: true, playsInline: true, preload: "none", tabIndex: -1 });
  film.setAttribute("aria-hidden", "true");
  const button = document.createElement("button");
  button.type = "button";
  let wanted = !quiet, seen = false;

  const turn = () => {
    button.className = wanted ? "" : "oynat";
    button.setAttribute("aria-label", wanted ? "Filmi durdur" : "Filmi oynat");
    if (!wanted || !seen || document.hidden) return film.pause();
    const address = `${box.dataset.film}${"dik" in box.dataset && upright.matches ? "-dik" : ""}.mp4`;
    if (film.getAttribute("src") !== address) {
      film.className = "";
      film.src = address;
    }
    film.play().catch(() => {}); // Tarayıcı izin vermezse ilk kare görünür kalır.
  };

  film.addEventListener("playing", () => (film.className = "oynuyor"));
  film.addEventListener("error", () => {
    film.className = "";
    button.hidden = true;
  });
  button.addEventListener("click", () => {
    wanted = !wanted;
    turn();
  });
  new IntersectionObserver((entries) => {
    const entry = entries.at(-1);
    if (seen === entry.isIntersecting) return;
    seen = entry.isIntersecting;
    if (seen && box.closest(".gorus") && film.readyState) film.currentTime = 0; // Seçilen silah baştan gösterilir.
    turn();
  }, { threshold: 0.05 }).observe(box);
  document.addEventListener("visibilitychange", turn);
  upright.addEventListener("change", turn);
  box.append(film, button);
  turn();
}

// --- Kapalı duran bir konuya giden bağlantı onu açar.
const unfold = () => {
  const topic = location.hash.length > 1 && document.getElementById(decodeURIComponent(location.hash.slice(1)));
  if (topic instanceof HTMLDetailsElement) {
    topic.open = true;
    topic.scrollIntoView();
  }
};
addEventListener("hashchange", unfold);
for (const link of all('a[href^="#"]')) link.addEventListener("click", () => setTimeout(unfold)); // Aynı bağlantıya ikinci kez basılınca da.
unfold();

// --- Sürüm bilgisi
const size = (bytes) => {
  const mb = bytes / 1048576;
  const [value, unit] = mb >= 1024 ? [mb / 1024, "GB"] : [mb, "MB"];
  return `${value.toLocaleString("tr-TR", { maximumFractionDigits: unit === "GB" ? 1 : 0 })} ${unit}`;
};

const valid = (file) => file?.url?.startsWith(RELEASES) && /^[0-9a-f]{64}$/i.test(file.sha256) && file.boyut > 0;

// Windows'ta kurulum dosyası; eski sürümlerde ve macOS'ta zip.
const download = (pack) => [pack?.kurulum, pack?.zip].find(valid);

function show(data) {
  const parts = data.platformlar ?? {};
  const windows = download(parts.windows), macos = download(parts.macos);

  for (const [name, file] of Object.entries({ windows, macos })) {
    if (!file) continue;
    for (const link of all(`[data-indir="${name}"]`)) {
      link.href = file.url;
      link.hidden = false;
    }
    for (const box of all(`[data-sha="${name}"]`)) {
      const code = document.createElement("code");
      code.textContent = file.sha256.toLowerCase();
      box.replaceChildren(code);
    }
  }
  if (macos) for (const part of all("[data-mac]")) part.hidden = false;
  if (!windows) return;

  const zip = windows === parts.windows.zip;
  for (const part of all("[data-kurulum]")) part.hidden = zip;
  for (const part of all("[data-zip]")) part.hidden = !zip;
  const name = windows.url.split("/").pop();
  for (const link of all("[data-dosya]")) link.textContent = name;
  for (const code of all("[data-komut]")) code.textContent = `Get-FileHash "$HOME\\Downloads\\${name}"`;

  const date = new Date(`${data.tarih}T12:00:00`);
  const day = isNaN(date) ? "" : date.toLocaleDateString("tr-TR", { day: "numeric", month: "long", year: "numeric" });
  const sizes = macos ? `Windows ${size(windows.boyut)}, macOS ${size(macos.boyut)}` : size(windows.boyut);
  for (const line of all("[data-surum]")) line.textContent = [`Sürüm ${data.surum}`, day, sizes].filter(Boolean).join("  ·  ");

  const open = (parts.windows.dosyalar ?? []).reduce((sum, file) => sum + (file.boyut || 0), 0);
  for (const row of all("[data-disk]")) {
    row.querySelector("dd").textContent = `İnen dosya ${size(windows.boyut)}` + (open > windows.boyut ? `, ${zip ? "açılınca" : "kurulunca"} ${size(open)}.` : ".");
    row.hidden = false;
  }

  // Sayfada oyunun güncelleme ekranı gibi ilk beş madde görünür, gerisi GitHub'daki sürüm sayfasındadır.
  if (data.notlar?.length) {
    if (/^\d+\.\d+\.\d+$/.test(data.surum)) for (const link of all("[data-surum-notu]")) link.href = `${RELEASES}tag/v${data.surum}`;
    for (const box of all("[data-notlar]")) {
      box.querySelector("ul").replaceChildren(...data.notlar.slice(0, 5).map((note) => {
        const item = document.createElement("li");
        item.textContent = note;
        return item;
      }));
      box.hidden = false;
    }
  }
}

// Sürüm notlarında günü henüz yazılmamış sürüm: günü yayımlanınca surum.json'dan gelir.
function dated(data) {
  const date = new Date(`${data.tarih}T12:00:00`);
  if (isNaN(date)) return;
  for (const time of all("[data-tarih]")) {
    if (time.dataset.tarih !== data.surum) continue;
    time.dateTime = data.tarih;
    time.textContent = date.toLocaleDateString("tr-TR", { day: "numeric", month: "long", year: "numeric" });
    time.hidden = false;
  }
}

fetch("surum.json", { cache: "no-cache" })
  .then((answer) => (answer.ok ? answer.json() : Promise.reject(new Error(answer.status))))
  .then((data) => {
    dated(data);
    show(data);
  })
  .catch(() => {
    for (const line of all("[data-surum]")) line.textContent = "Sürüm bilgisi okunamadı. Düğme GitHub’daki son sürüm sayfasını açar.";
  });

for (const button of all("[data-kopyala]")) {
  button.addEventListener("click", async () => {
    try {
      await navigator.clipboard.writeText(button.previousElementSibling.textContent);
      button.textContent = "Kopyalandı";
    } catch {
      getSelection().selectAllChildren(button.previousElementSibling);
      button.textContent = "Seçildi";
    }
    setTimeout(() => (button.textContent = "Kopyala"), 2000);
  });
}
