// Sürüm bilgisini surum.json'dan okur. Okunamazsa düğmeler HTML'deki adreste, GitHub'daki son sürüm sayfasında kalır.
"use strict";

const RELEASES = "https://github.com/tariktunc/estergon/releases/";
const all = (query) => document.querySelectorAll(query);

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
  for (const line of all("[data-surum]")) line.textContent = [`Sürüm ${data.surum}`, day, sizes, "hesap gerekmez"].filter(Boolean).join("  ·  ");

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
