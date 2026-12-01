// InfoTech — motor de animação da landing (sem bibliotecas).
// Mesmo método do manual: entrada única ao rolar, cascata de 100 ms, mola convertida em linear().
(function () {
  "use strict";
  var motion = document.documentElement.classList.contains("motion");

  // ---------- mola → curva CSS linear() ----------
  function spring(o) {
    var w0 = Math.sqrt(o.stiffness / o.mass);
    var z = o.damping / (2 * Math.sqrt(o.stiffness * o.mass));
    var wd = w0 * Math.sqrt(1 - z * z);
    function pos(t) { return 1 - Math.exp(-z * w0 * t) * (Math.cos(wd * t) + (z * w0 / wd) * Math.sin(wd * t)); }
    var end = 0;
    for (var t = 0; t < 10; t += 0.004) if (Math.abs(1 - pos(t)) > 0.005) end = t;
    var pts = [];
    for (var i = 0; i <= 48; i++) pts.push(+pos(end * i / 48).toFixed(4));
    pts[48] = 1;
    return { easing: "linear(" + pts.join(", ") + ")", duration: end };
  }
  var FAQ = spring({ stiffness: 80, damping: 12, mass: 0.8 });
  var PILL = spring({ stiffness: 250, damping: 30, mass: 1 });

  var faq = document.getElementById("faq");
  if (faq) {
    faq.style.setProperty("--spring", FAQ.easing);
    faq.style.setProperty("--sd", FAQ.duration.toFixed(3) + "s");
  }

  // ---------- título letra a letra (blur 8 px, 20 ms por letra, começa em 100 ms) ----------
  document.querySelectorAll("[data-reveal]").forEach(function (h) {
    var i = 0;
    function split(node) {
      var out = document.createDocumentFragment();
      node.childNodes.forEach(function (child) {
        if (child.nodeType === 3) {
          child.textContent.split(/(\s+)/).forEach(function (part) {
            if (!part) return;
            if (/^\s+$/.test(part)) { out.appendChild(document.createTextNode(" ")); return; }
            var w = document.createElement("span");
            w.className = "w";
            w.setAttribute("aria-hidden", "true");
            for (var c = 0; c < part.length; c++) {
              var l = document.createElement("span");
              l.className = "l";
              l.style.setProperty("--d", (0.1 + i++ * 0.02).toFixed(2) + "s");
              l.textContent = part[c];
              w.appendChild(l);
            }
            out.appendChild(w);
          });
        } else {
          var clone = child.cloneNode(false);
          clone.appendChild(split(child));
          out.appendChild(clone);
        }
      });
      return out;
    }
    var frag = split(h);
    h.textContent = "";
    h.appendChild(frag);
  });

  // ---------- entrada ao rolar: liga .m-in uma vez quando ~20% da seção aparece ----------
  var scopes = document.querySelectorAll("[data-scope]");
  if (!motion || !("IntersectionObserver" in window)) {
    scopes.forEach(function (s) { s.classList.add("m-in"); });
  } else {
    scopes.forEach(function (s) {
      if (s.hasAttribute("data-now")) {
        requestAnimationFrame(function () { requestAnimationFrame(function () { s.classList.add("m-in"); }); });
        return;
      }
      var amount = parseFloat(s.getAttribute("data-amount") || "0.2");
      var io = new IntersectionObserver(function (entries) {
        entries.forEach(function (e) {
          if (e.isIntersecting) { s.classList.add("m-in"); io.disconnect(); }
        });
      }, { threshold: Math.min(amount, 0.2), rootMargin: "0px 0px -10% 0px" });
      io.observe(s);
    });
  }

  // ---------- header: borda ao rolar ----------
  var header = document.querySelector(".header");
  function onScrollHeader() { header.classList.toggle("scrolled", scrollY > 8); }
  addEventListener("scroll", onScrollHeader, { passive: true });
  onScrollHeader();

  // ---------- pílula que segue o mouse no menu (só desliza entre itens) ----------
  var nav = document.getElementById("nav");
  if (nav) {
    var hl = nav.querySelector(".hl");
    var visible = false;
    nav.querySelectorAll("a").forEach(function (a) {
      a.addEventListener("mouseenter", function () {
        hl.style.transition = visible && motion
          ? "transform " + PILL.duration.toFixed(3) + "s " + PILL.easing + ", width " + PILL.duration.toFixed(3) + "s " + PILL.easing
          : "none";
        hl.style.transform = "translateX(" + a.offsetLeft + "px)";
        hl.style.width = a.offsetWidth + "px";
        hl.style.opacity = "1";
        visible = true;
      });
    });
    nav.addEventListener("mouseleave", function () { hl.style.opacity = "0"; visible = false; });
  }

  // ---------- faixa infinita: 4 cópias do conteúdo ----------
  var mq = document.getElementById("mq");
  if (mq) {
    var track = mq.querySelector(".mq-track");
    for (var k = 0; k < 3; k++) {
      var copy = track.cloneNode(true);
      copy.setAttribute("aria-hidden", "true");
      mq.appendChild(copy);
    }
  }

  // ---------- painel do hero inclina com o mouse (distância ÷ 25, limitado) ----------
  var desk = document.getElementById("desk");
  if (desk && motion && matchMedia("(hover: hover)").matches) {
    desk.addEventListener("mousemove", function (e) {
      var r = desk.getBoundingClientRect();
      var x = Math.max(-6, Math.min(6, (e.clientX - r.left - r.width / 2) / 25 / 4));
      var y = Math.max(-6, Math.min(6, (e.clientY - r.top - r.height / 2) / 25 / 4));
      desk.style.transform = "rotateY(" + x.toFixed(2) + "deg) rotateX(" + (-y).toFixed(2) + "deg)";
    });
    desk.addEventListener("mouseleave", function () { desk.style.transform = ""; });
  }

  // ---------- widget de demonstração: valores mudam devagar, como no app (1 s) ----------
  var widget = document.getElementById("widget");
  if (widget) {
    var state = { cpu: 13, cput: 58, gpu: 8, gput: 49, ram: 61 };
    var limits = { cpu: [4, 46], cput: [44, 82], gpu: [2, 38], gput: [40, 71], ram: [55, 68] };
    var steps = { cpu: 7, cput: 2, gpu: 6, gput: 2, ram: 1 };
    var els = {};
    widget.querySelectorAll("[data-m]").forEach(function (el) { els[el.getAttribute("data-m")] = el; });
    var tick = function () {
      if (document.hidden) return; // pausa quando a aba está oculta (mesma regra do app)
      Object.keys(state).forEach(function (key) {
        var lim = limits[key];
        var v = state[key] + Math.round((Math.random() - 0.5) * 2 * steps[key]);
        state[key] = Math.max(lim[0], Math.min(lim[1], v));
        var isTemp = key === "cput" || key === "gput";
        var text = state[key] + (isTemp ? "°" : "%");
        if (els[key].textContent !== text) els[key].textContent = text; // só redesenha o que mudou
        els[key].classList.toggle("hot", isTemp && state[key] >= 80);
      });
    };
    setInterval(tick, 1000);
  }

  // ---------- abas da seção Personalizar ----------
  var pages = [
    {
      img: "img/configuracoes-inicio.png",
      alt: "Página Início: prévia do widget e atalhos para Métricas, Aparência e Comportamento",
      title: "Uma prévia ao vivo antes de tudo",
      text: "A página inicial mostra o widget com o seu visual atual e um resumo do que está ligado.",
      items: ["Prévia com valores de exemplo", "Resumo de métricas, aparência e comportamento", "Abre pelo ícone da bandeja"]
    },
    {
      img: "img/configuracoes-metricas.png",
      alt: "Página Métricas: escolha de quais leituras aparecem no widget",
      title: "Escolha o que aparece",
      text: "Ligue só o que importa para você. Cada métrica desligada é uma leitura a menos e memória a menos.",
      items: ["Uso e temperatura da CPU", "Uso e temperatura da GPU", "Uso da RAM"]
    },
    {
      img: "img/configuracoes-aparencia.png",
      alt: "Página Aparência: layout, tema, cor de destaque, opacidade, tamanho do texto e modo compacto",
      title: "Combine com o seu setup",
      text: "Layout, tema, cor dos rótulos e transparência do fundo, com a mudança aplicada no mesmo instante.",
      items: ["Horizontal ou vertical", "Sete cores de destaque ou uma sua", "Opacidade, tamanho do texto e modo compacto"]
    },
    {
      img: "img/configuracoes-comportamento.png",
      alt: "Página Comportamento: sempre visível, travar posição, iniciar com o Windows, intervalo e alerta de temperatura",
      title: "Do jeito que você trabalha",
      text: "Controle como o widget se comporta na tela e quando ele abre.",
      items: ["Sempre visível e travar posição", "Iniciar com o Windows, até como administrador", "Intervalo de leitura, unidade e alerta de temperatura"]
    }
  ];
  var check = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M5 12l5 5L20 7"/></svg>';
  var shotImg = document.getElementById("shotImg");
  var shotCopy = document.getElementById("shotCopy");
  var tabs = document.querySelectorAll(".tab");
  function esc(s) { return s.replace(/[&<>"]/g, function (c) { return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c]; }); }
  function showTab(n, animate) {
    var p = pages[n];
    tabs.forEach(function (t, i) { t.setAttribute("aria-selected", i === n ? "true" : "false"); });
    shotImg.src = p.img;
    shotImg.alt = p.alt;
    shotCopy.innerHTML = "<h3>" + esc(p.title) + "</h3><p>" + esc(p.text) + "</p><ul>" +
      p.items.map(function (it) { return "<li>" + check + "<span>" + esc(it) + "</span></li>"; }).join("") + "</ul>";
    if (animate && motion) {
      [shotImg.parentNode, shotCopy].forEach(function (el) {
        el.classList.remove("tab-anim"); void el.offsetWidth; el.classList.add("tab-anim");
      });
    }
  }
  pages.forEach(function (p) { var im = new Image(); im.src = p.img; }); // pré-carrega
  tabs.forEach(function (t) {
    t.addEventListener("click", function () { showTab(+t.getAttribute("data-tab"), true); });
    t.addEventListener("keydown", function (e) {
      var n = +t.getAttribute("data-tab");
      if (e.key === "ArrowRight" || e.key === "ArrowLeft") {
        var next = (n + (e.key === "ArrowRight" ? 1 : pages.length - 1)) % pages.length;
        tabs[next].focus();
        showTab(next, true);
      }
    });
  });
  if (shotImg) showTab(0, false);

  // ---------- arquitetura ligada à rolagem: --p de 0 a 1, suavizado por mola ----------
  var arch = document.getElementById("arch");
  if (arch) {
    if (!motion) { arch.style.setProperty("--p", "1"); return; }
    var x = 0, v = 0, last = 0, running = false;
    function target() {
      var r = arch.getBoundingClientRect(), vh = innerHeight;
      return Math.max(0, Math.min(1, (0.9 * vh - r.top) / (0.4 * vh)));
    }
    function frame(now) {
      var dt = Math.min(0.032, (now - last) / 1000 || 0.016);
      last = now;
      var goal = target();
      var a = (-100 * (x - goal) - 15 * v) / 0.1;
      // passos menores evitam instabilidade com massa pequena
      for (var s = 0; s < 4; s++) { v += a * dt / 4; x += v * dt / 4; a = (-100 * (x - goal) - 15 * v) / 0.1; }
      arch.style.setProperty("--p", x.toFixed(4));
      if (Math.abs(x - goal) > 0.0005 || Math.abs(v) > 0.0005) requestAnimationFrame(frame);
      else { arch.style.setProperty("--p", goal.toFixed(4)); running = false; }
    }
    function kick() {
      if (running) return;
      running = true;
      last = performance.now();
      requestAnimationFrame(frame);
    }
    addEventListener("scroll", kick, { passive: true });
    addEventListener("resize", kick);
    kick();
  }
})();
