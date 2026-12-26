// Sürüm bilgisini surum.json'dan okur. Okunamazsa düğmeler HTML'deki adreste, GitHub'daki son sürüm sayfasında kalır.
"use strict";

const RELEASES = "https://github.com/tariktunc/kok-bori/releases/";
const all = (query) => document.querySelectorAll(query);

const size = (bytes) => {
  const mb = bytes / 1048576;
  const [value, unit] = mb >= 1024 ? [mb / 1024, "GB"] : [mb, "MB"];
  return `${value.toLocaleString("tr-TR", { maximumFractionDigits: unit === "GB" ? 1 : 0 })} ${unit}`;
};

const valid = (zip) => zip?.url?.startsWith(RELEASES) && /^[0-9a-f]{64}$/i.test(zip.sha256) && zip.boyut > 0;

function show(data) {
  const { windows, macos } = data.platformlar ?? {};
  const packages = { windows, macos };

  for (const [name, pack] of Object.entries(packages)) {
    if (!valid(pack?.zip)) continue;
    for (const link of all(`[data-indir="${name}"]`)) {
      link.href = pack.zip.url;
      link.hidden = false;
    }
    for (const box of all(`[data-sha="${name}"]`)) {
      const code = document.createElement("code");
      code.textContent = pack.zip.sha256.toLowerCase();
      box.replaceChildren(code);
    }
  }
  const mac = valid(macos?.zip);
  if (mac) for (const part of all("[data-mac]")) part.hidden = false;
  if (!valid(windows?.zip)) return;

  const date = new Date(`${data.tarih}T12:00:00`);
  const day = isNaN(date) ? "" : date.toLocaleDateString("tr-TR", { day: "numeric", month: "long", year: "numeric" });
  const sizes = mac ? `Windows ${size(windows.zip.boyut)}, macOS ${size(macos.zip.boyut)}` : size(windows.zip.boyut);
  for (const line of all("[data-surum]")) line.textContent = [`Sürüm ${data.surum}`, day, sizes, "kurulum ve hesap gerekmez"].filter(Boolean).join("  ·  ");

  const open = (windows.dosyalar ?? []).reduce((sum, file) => sum + (file.boyut || 0), 0);
  for (const row of all("[data-disk]")) {
    row.querySelector("dd").textContent = `İnen dosya ${size(windows.zip.boyut)}` + (open > windows.zip.boyut ? `, açılınca ${size(open)}.` : ".");
    row.hidden = false;
  }

  if (data.notlar?.length) {
    for (const box of all("[data-notlar]")) {
      box.querySelector("ul").replaceChildren(...data.notlar.map((note) => {
        const item = document.createElement("li");
        item.textContent = note;
        return item;
      }));
      box.hidden = false;
    }
  }
}

fetch("surum.json", { cache: "no-cache" })
  .then((answer) => (answer.ok ? answer.json() : Promise.reject(new Error(answer.status))))
  .then(show)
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
