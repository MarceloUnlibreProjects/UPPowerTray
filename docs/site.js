(() => {
  const key = "up-powertray.language";
  const valid = value => ["en","pt"].includes(value);
  const query = new URLSearchParams(location.search).get("lang");
  let saved;
  try { saved = localStorage.getItem(key); } catch {}
  const browser = /^pt(-|$)/i.test(navigator.language) ? "pt" : "en";
  const buttons = document.querySelectorAll("[data-set]");
  const plans = [
    ["Leaf","Power saver","Economia de energia"],
    ["Gamepad","High performance","Alto desempenho"],
    ["Briefcase","Balanced","Equilibrado"]
  ];
  let index = 0;
  let language;
  function renderPlan() {
    const [symbol,en,pt] = plans[index];
    document.querySelector("#switch img").src = "assets/" + symbol + ".png";
    document.querySelector("#plan").textContent = language === "pt" ? pt : en;
  }
  function localize(next) {
    language = next;
    const pt = next === "pt";
    document.documentElement.lang = pt ? "pt-BR" : "en";
    document.title = "UP PowerTray — " + (pt ? "Planos de energia do Windows" : "Windows power plan switcher");
    for (const button of buttons) button.setAttribute("aria-pressed",button.dataset.set === next);
    document.querySelectorAll("[data-shot]").forEach(link => {
      const img = link.querySelector("img[data-pt]");
      if (!img.dataset.en) img.dataset.en = img.alt;
      img.alt = img.dataset[next];
      img.src = link.href = "assets/" + link.dataset.shot + "-" + next + ".png";
    });
    renderPlan();
  }
  for (const button of buttons) button.addEventListener("click", () => {
    localize(button.dataset.set);
    try { localStorage.setItem(key, language); } catch {}
    const url = new URL(location.href);
    url.searchParams.set("lang", language);
    try { history.replaceState(null,"",url); } catch {}
  });
  document.querySelector("#switch").addEventListener("click", () => {
    index = (index + 1) % plans.length;
    renderPlan();
  });
  localize(valid(query) ? query : valid(saved) ? saved : browser);
  document.querySelector(".lang").hidden = document.querySelector("#demo").hidden = false;
})();
