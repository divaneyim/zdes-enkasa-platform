/**
 * ZDES & ENKASA PAY CLIENT APPLICATION
 * - History API router with dedicated /urun/{id} Product Detail Pages (direct load + pushState + popstate)
 * - 1:1 shared catalog contract with ZDES.Web backend (5 products, 13 local SVG variants, live capacity pricing)
 * - XSS-safe DOM rendering (all dynamic values HTML-escaped)
 * - WCAG 2.1 AA / Apple HIG dialog accessibility (Escape, focus trap, focus restore, body scroll lock)
 * - Express "Hemen Al" isolated from existing bag; opt-in demo card helper (never overwrites user input)
 */

(() => {
  'use strict';

  const LEGACY_ID_ALIASES = {
    'iphone-16-pro': 'zphone-16-pro',
    'denkphone-16-pro': 'zphone-16-pro',
    'macbook-pro-14': 'zbook-pro-14',
    'denkbook-pro-14': 'zbook-pro-14',
    'ipad-pro-11': 'zpad-ultra-11',
    'denkpad-ultra-11': 'zpad-ultra-11',
    'apple-watch-ultra-2': 'zwatch-ultra-2',
    'denkwatch-ultra-2': 'zwatch-ultra-2',
    'airpods-pro-2': 'zpods-pro-2',
    'denkpods-pro-2': 'zpods-pro-2',
  };

  const COLOR_HEX_MAP = {
    'Çöl Titanyum': '#c4a889',
    'Doğal Titanyum': '#9f9a94',
    'Beyaz': '#f1f5f9',
    'Siyah': '#1e293b',
    'Uzay Grisi': '#4b5563',
    'Gümüş': '#d1d5db',
    'Siyah Titanyum': '#1f2937',
    'Grafit': '#374151',
  };

  const FALLBACK_CATALOG = [
    {
      id: 'zphone-16-pro',
      ad: 'ZPhone 16 Pro',
      kategori: 'Telefon',
      birimFiyat: 75999.0,
      resimUrl: '/images/products/zphone-16-pro-col.svg',
      aciklama: 'Titanyum gövde. 3nm yeni nesil işlemci. Profesyonel üçlü kamera sistemi.',
      detayAciklama: 'Havacılık sınıfı 5. derece titanyum kasa, 120Hz uyarlanabilir OLED ekran ve 48 MP ana kamera sensörüyle gün boyu kesintisiz performans sunar.',
      renkler: ['Çöl Titanyum', 'Doğal Titanyum', 'Beyaz', 'Siyah'],
      renkGorselleri: {
        'Çöl Titanyum': '/images/products/zphone-16-pro-col.svg',
        'Doğal Titanyum': '/images/products/zphone-16-pro-dogal.svg',
        'Beyaz': '/images/products/zphone-16-pro-beyaz.svg',
        'Siyah': '/images/products/zphone-16-pro-siyah.svg',
      },
      kapasiteler: ['128 GB', '256 GB', '512 GB', '1 TB'],
      kapasiteFiyatFarki: {
        '128 GB': 0,
        '256 GB': 5000,
        '512 GB': 12000,
        '1 TB': 22000,
      },
      teknikOzellikler: {
        'Ekran': '6.3 inç OLED 120Hz',
        'İşlemci': 'ZCore A18 Pro (3nm)',
        'Kamera': '48 MP Ana + 48 MP Ultra Geniş + 5x Telefoto',
        'Gövde': '5. Derece Titanyum, IP68',
        'Bağlantı': '5G, Wi-Fi 7, USB-C',
        'Garanti': '24 Ay ZDES Türkiye Garantisi',
      },
      stokAdedi: 18,
    },
    {
      id: 'zbook-pro-14',
      ad: 'ZBook Pro 14 inç',
      kategori: 'Bilgisayar',
      birimFiyat: 84999.0,
      resimUrl: '/images/products/zbook-pro-14-uzay.svg',
      aciklama: '14 çekirdekli profesyonel mimari. Mini-LED XDR ekran. 22 saat pil ömrü.',
      detayAciklama: 'Yazılım geliştirme, 3D tasarım ve video kurgu iş yükleri için tasarlanan alüminyum yekpare gövdeli ZBook Pro 14, sessiz soğutma ve stüdyo ses sistemiyle gelir.',
      renkler: ['Uzay Grisi', 'Gümüş'],
      renkGorselleri: {
        'Uzay Grisi': '/images/products/zbook-pro-14-uzay.svg',
        'Gümüş': '/images/products/zbook-pro-14-gumus.svg',
      },
      kapasiteler: ['512 GB SSD', '1 TB SSD', '2 TB SSD'],
      kapasiteFiyatFarki: {
        '512 GB SSD': 0,
        '1 TB SSD': 10000,
        '2 TB SSD': 24000,
      },
      teknikOzellikler: {
        'Ekran': '14.2 inç Mini-LED XDR (1600 nit)',
        'İşlemci': 'ZSilicon M4 Pro (14 Çekirdek)',
        'Bellek': '24 GB Birleşik Bellek',
        'Pil Ömrü': '22 Saate Kadar',
        'Portlar': '3x Thunderbolt 4, HDMI, SDXC, MagCharge',
        'Garanti': '24 Ay ZDES Türkiye Garantisi',
      },
      stokAdedi: 11,
    },
    {
      id: 'zpad-ultra-11',
      ad: 'ZPad Ultra 11 inç',
      kategori: 'Tablet',
      birimFiyat: 45999.0,
      resimUrl: '/images/products/zpad-ultra-11-uzay.svg',
      aciklama: 'Tandem OLED ultra parlak ekran. 5.1 mm ultra ince gövde. Yeni nesil çip.',
      detayAciklama: 'Çift katmanlı OLED paneli, manyetik kalem desteği ve masaüstü sınıfı işlem gücüyle yaratıcı profesyoneller ve mobil çalışma için tasarlandı.',
      renkler: ['Uzay Grisi', 'Gümüş'],
      renkGorselleri: {
        'Uzay Grisi': '/images/products/zpad-ultra-11-uzay.svg',
        'Gümüş': '/images/products/zpad-ultra-11-gumus.svg',
      },
      kapasiteler: ['256 GB', '512 GB', '1 TB'],
      kapasiteFiyatFarki: {
        '256 GB': 0,
        '512 GB': 8000,
        '1 TB': 18000,
      },
      teknikOzellikler: {
        'Ekran': '11 inç Tandem OLED 120Hz',
        'İşlemci': 'ZSilicon M4',
        'İncelik': '5.1 mm Alüminyum Gövde',
        'Ses': '4 Hoparlörlü Uzamsal Ses',
        'Bağlantı': 'Wi-Fi 6E, USB-C / Thunderbolt',
        'Garanti': '24 Ay ZDES Türkiye Garantisi',
      },
      stokAdedi: 15,
    },
    {
      id: 'zwatch-ultra-2',
      ad: 'ZWatch Ultra Titanyum',
      kategori: 'Saat',
      birimFiyat: 42999.0,
      resimUrl: '/images/products/zwatch-ultra-2-siyah.svg',
      aciklama: '49 mm korozyona dayanıklı titanyum gövde. 3000 nit parlaklık. Çift frekans GPS.',
      detayAciklama: 'Zorlu doğa koşulları, dalış ve dayanıklılık sporları için üretilen safir kristal ekranlı ZWatch Ultra, 72 saate kadar uzatılmış pil modu sunar.',
      renkler: ['Siyah Titanyum', 'Doğal Titanyum'],
      renkGorselleri: {
        'Siyah Titanyum': '/images/products/zwatch-ultra-2-siyah.svg',
        'Doğal Titanyum': '/images/products/zwatch-ultra-2-dogal.svg',
      },
      kapasiteler: ['GPS + Cellular 49 mm'],
      kapasiteFiyatFarki: {
        'GPS + Cellular 49 mm': 0,
      },
      teknikOzellikler: {
        'Kasa': '49 mm Titanyum, Safir Ön Cam',
        'Parlaklık': '3000 nit Always-On Retina',
        'Su Dayanıklılığı': '100 m (EN13319 Dalış Sertifikalı)',
        'Konum': 'Çift Frekanslı L1 + L5 Hassas GPS',
        'Sensörler': 'EKG, Kandaki Oksijen, Derinlik Ölçer',
        'Garanti': '24 Ay ZDES Türkiye Garantisi',
      },
      stokAdedi: 9,
    },
    {
      id: 'zpods-pro-2',
      ad: 'ZPods Pro (USB-C)',
      kategori: 'Ses',
      birimFiyat: 10999.0,
      resimUrl: '/images/products/zpods-pro-2-beyaz.svg',
      aciklama: 'Aktif Gürültü Engelleme ve Adaptif Şeffaf Mod. USB-C Hızlı Şarj Kutusu.',
      detayAciklama: 'Kişiselleştirilmiş uzamsal ses, 2 kata kadar daha güçlü aktif gürültü engelleme ve IP54 toz/ter dayanıklılığıyla her ortamda kristal netliğinde ses.',
      renkler: ['Beyaz', 'Grafit'],
      renkGorselleri: {
        'Beyaz': '/images/products/zpods-pro-2-beyaz.svg',
        'Grafit': '/images/products/zpods-pro-2-grafit.svg',
      },
      kapasiteler: ['Standart'],
      kapasiteFiyatFarki: {
        'Standart': 0,
      },
      teknikOzellikler: {
        'Ses Çipi': 'ZAudio H2',
        'Gürültü Engelleme': 'Aktif ANC + Adaptif Şeffaf Mod',
        'Pil Ömrü': '6 Saat (Şarj Kutusuyla 30 Saat)',
        'Dayanıklılık': 'IP54 Toz, Ter ve Suya Dayanıklı',
        'Şarj': 'USB-C & Kablosuz Şarj',
        'Garanti': '24 Ay ZDES Türkiye Garantisi',
      },
      stokAdedi: 34,
    },
  ];

  // =========================================================================
  // STATE & ACCESSIBLE MODAL MANAGER
  // =========================================================================
  const State = {
    allProducts: [],
    activeCategory: 'Tümü',
    cardSelection: {}, // { [productId]: { color, capacity } }
    pdpProduct: null,
    pdpColor: '',
    pdpCapacity: '',
    bag: safeReadStorage('zdes_bag_v3', []),
    orders: safeReadStorage('zdes_orders_v3', []),
    checkoutMode: 'bag', // 'bag' | 'express'
    expressItem: null,
    checkoutTotals: { araToplam: 0, kdvTutari: 0, netToplam: 0 },
    selectedInstallment: 1,
    current3DS: {
      islemId: null,
      demoOtp: null,
      timerInterval: null,
      remainingSeconds: 180,
      remainingAttempts: 3,
      orderNo: null,
      amount: 0,
      installment: 1,
      cardNum: '',
      sourceType: '',
      itemsSnapshot: [],
    },
    dialogStack: [],
  };

  function safeReadStorage(key, fallback) {
    try {
      const raw = localStorage.getItem(key);
      if (!raw) return fallback;
      const parsed = JSON.parse(raw);
      return Array.isArray(parsed) ? parsed : fallback;
    } catch {
      return fallback;
    }
  }

  function escapeHtml(val) {
    return String(val ?? '')
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#39;');
  }

  function formatTL(num) {
    return (
      Number(num || 0).toLocaleString('tr-TR', {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
      }) + ' TL'
    );
  }

  function normalizeProductId(id) {
    const clean = String(id || '').trim().toLowerCase();
    return LEGACY_ID_ALIASES[clean] || clean;
  }

  function getVariantImage(product, color) {
    if (product.renkGorselleri && color && product.renkGorselleri[color]) {
      return product.renkGorselleri[color];
    }
    return product.resimUrl || '/images/products/zphone-16-pro-col.svg';
  }

  function getVariantDelta(product, capacity) {
    if (product.kapasiteFiyatFarki && capacity && typeof product.kapasiteFiyatFarki[capacity] === 'number') {
      return product.kapasiteFiyatFarki[capacity];
    }
    return 0;
  }

  function getVariantUnitPrice(product, capacity) {
    return Number(product.birimFiyat || 0) + getVariantDelta(product, capacity);
  }

  function computeInclusiveVat(netTotal) {
    const net = Math.round(Number(netTotal || 0) * 100) / 100;
    const kdv = Math.round(((net * 0.2) / 1.2) * 100) / 100;
    const ara = Math.round((net - kdv) * 100) / 100;
    return { araToplam: ara, kdvTutari: kdv, netToplam: net };
  }

  // Accessible Dialog Open / Close with Focus Trap & Focus Restore
  function getFocusableElements(container) {
    return Array.from(
      container.querySelectorAll(
        'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])'
      )
    ).filter((el) => el.offsetParent !== null);
  }

  function openDialog(el) {
    if (!el) return;
    const previousFocus = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    if (!State.dialogStack.some((d) => d.el === el)) {
      State.dialogStack.push({ el, previousFocus });
    }
    el.classList.add('open');
    el.setAttribute('aria-hidden', 'false');
    document.body.classList.add('modal-open');

    requestAnimationFrame(() => {
      const focusables = getFocusableElements(el);
      if (focusables.length > 0) focusables[0].focus();
    });
  }

  function closeDialog(el) {
    if (!el) return;
    el.classList.remove('open');
    el.setAttribute('aria-hidden', 'true');

    const idx = State.dialogStack.findIndex((d) => d.el === el);
    let previousFocus = null;
    if (idx !== -1) {
      previousFocus = State.dialogStack[idx].previousFocus;
      State.dialogStack.splice(idx, 1);
    }
    if (State.dialogStack.length === 0) {
      document.body.classList.remove('modal-open');
    }
    if (previousFocus && document.contains(previousFocus)) {
      previousFocus.focus();
    }
  }

  function handleGlobalKeydown(e) {
    if (State.dialogStack.length === 0) return;
    const topDialog = State.dialogStack[State.dialogStack.length - 1].el;

    if (e.key === 'Escape') {
      e.preventDefault();
      if (topDialog.id === 'modal3DS') close3DSModal();
      else if (topDialog.id === 'checkoutViewOverlay') closeCheckoutView();
      else if (topDialog.id === 'bagDrawerOverlay') toggleBagDrawer(false);
      else if (topDialog.id === 'orderSuccessModal') closeOrderSuccessModal();
      else if (topDialog.id === 'ordersModal') closeOrdersModal();
      return;
    }

    if (e.key === 'Tab') {
      const focusables = getFocusableElements(topDialog);
      if (focusables.length === 0) return;
      const first = focusables[0];
      const last = focusables[focusables.length - 1];
      if (e.shiftKey && document.activeElement === first) {
        e.preventDefault();
        last.focus();
      } else if (!e.shiftKey && document.activeElement === last) {
        e.preventDefault();
        first.focus();
      }
    }
  }

  // =========================================================================
  // INITIALIZATION & EVENT WIRING
  // =========================================================================
  document.addEventListener('DOMContentLoaded', async () => {
    bindStaticEvents();
    updateBagBadge();
    await loadProducts();
    await handleRoute();
  });

  function bindStaticEvents() {
    document.addEventListener('keydown', handleGlobalKeydown);
    window.addEventListener('popstate', () => {
      handleRoute();
    });

    // Delegate internal link clicks for /urun/{id} & home navigation (preserving Ctrl/Cmd/Shift new-tab)
    document.addEventListener('click', (e) => {
      const anchor = e.target instanceof Element ? e.target.closest('a[href]') : null;
      if (!anchor) return;
      if (e.metaKey || e.ctrlKey || e.shiftKey || e.altKey || e.button !== 0) return;

      const productLink = anchor.getAttribute('data-product-link');
      const navCat = anchor.getAttribute('data-nav-category');
      const navHome = anchor.getAttribute('data-nav-home');

      if (productLink) {
        e.preventDefault();
        navigateToProduct(productLink);
        return;
      }

      if (navCat) {
        e.preventDefault();
        navigateToCategory(navCat);
        return;
      }

      if (navHome) {
        e.preventDefault();
        navigateHome();
      }
    });

    // Category filter pills in catalog
    document.querySelectorAll('[data-category-pill]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const cat = btn.getAttribute('data-category-pill') || 'Tümü';
        applyCategoryFilter(cat, false);
      });
    });

    // Hero express buy
    document.getElementById('btnHeroExpressBuy')?.addEventListener('click', () => {
      const p = State.allProducts.find((x) => x.id === 'zphone-16-pro') || State.allProducts[0];
      if (!p) return;
      startExpressBuy(p, p.renkler?.[0] || 'Standart', p.kapasiteler?.[0] || 'Standart');
    });

    // Nav & Drawer buttons
    document.getElementById('btnOpenBagNav')?.addEventListener('click', () => toggleBagDrawer(true));
    document.getElementById('btnCloseBag')?.addEventListener('click', () => toggleBagDrawer(false));
    document.getElementById('bagDrawerOverlay')?.addEventListener('click', (e) => {
      if (e.target && e.target.id === 'bagDrawerOverlay') toggleBagDrawer(false);
    });
    document.getElementById('btnProceedCheckout')?.addEventListener('click', () => openCheckoutView('bag'));

    // Orders modal
    document.getElementById('btnOpenOrdersNav')?.addEventListener('click', openOrdersModal);
    document.getElementById('btnCloseOrders')?.addEventListener('click', closeOrdersModal);
    document.getElementById('ordersModal')?.addEventListener('click', (e) => {
      if (e.target && e.target.id === 'ordersModal') closeOrdersModal();
    });

    // Checkout buttons & card inputs
    document.getElementById('btnCloseCheckout')?.addEventListener('click', closeCheckoutView);
    document.getElementById('btnStart3DS')?.addEventListener('click', start3DSecurePayment);
    document.getElementById('btnFillDemoCredit')?.addEventListener('click', () => {
      fillDemoCard('9999000000000004', 'CAN DEMIR', '12/30', '123');
    });
    document.getElementById('btnFillDemoDebit')?.addEventListener('click', () => {
      fillDemoCard('9998000000000005', 'CAN DEMIR', '12/30', '123');
    });
    document.getElementById('btnClearCardForm')?.addEventListener('click', clearCardForm);

    document.getElementById('cardInputNumber')?.addEventListener('input', (e) => onCardNumberInput(e.target));
    document.getElementById('cardInputExpiry')?.addEventListener('input', (e) => onExpiryInput(e.target));
    document.getElementById('cardInputCvv')?.addEventListener('input', (e) => {
      e.target.value = e.target.value.replace(/\D/g, '').slice(0, 3);
    });

    // 3DS modal & OTP inputs
    document.getElementById('btnClose3DS')?.addEventListener('click', close3DSModal);
    document.getElementById('btnVerify3DS')?.addEventListener('click', verify3DSOtp);
    document.getElementById('btnPasteSmsOtp')?.addEventListener('click', pasteSmsOtpCode);

    const otpBoxes = Array.from(document.querySelectorAll('.otp-digit-box'));
    otpBoxes.forEach((box, idx) => {
      box.addEventListener('input', () => {
        box.value = box.value.replace(/\D/g, '').slice(0, 1);
        if (box.value.length === 1 && idx < otpBoxes.length - 1) {
          otpBoxes[idx + 1].focus();
        }
      });
      box.addEventListener('keydown', (e) => {
        if (e.key === 'Backspace' && !box.value && idx > 0) {
          otpBoxes[idx - 1].focus();
        }
      });
      box.addEventListener('paste', (e) => {
        const text = (e.clipboardData?.getData('text') || '').replace(/\D/g, '').slice(0, 6);
        if (text.length > 0) {
          e.preventDefault();
          for (let i = 0; i < otpBoxes.length; i++) {
            otpBoxes[i].value = text[i] || '';
          }
          otpBoxes[Math.min(text.length, 5)].focus();
        }
      });
    });

    // Receipt modal
    document.getElementById('btnContinueShopping')?.addEventListener('click', closeOrderSuccessModal);
    document.getElementById('btnRefundOrder')?.addEventListener('click', () => requestRefund());
  }

  // =========================================================================
  // CATALOG LOADING & ROUTING (/ and /urun/{id})
  // =========================================================================
  async function loadProducts() {
    try {
      const res = await fetch('/api/urunler');
      if (!res.ok) throw new Error('Katalog alınamadı');
      const data = await res.json();
      if (Array.isArray(data) && data.length > 0) {
        State.allProducts = data;
      } else {
        State.allProducts = FALLBACK_CATALOG;
      }
    } catch {
      State.allProducts = FALLBACK_CATALOG;
    }

    State.allProducts.forEach((p) => {
      if (!State.cardSelection[p.id]) {
        State.cardSelection[p.id] = {
          color: p.renkler?.[0] || 'Standart',
          capacity: p.kapasiteler?.[0] || 'Standart',
        };
      }
    });

    applyCategoryFilter(State.activeCategory, false);
  }

  async function handleRoute() {
    const path = window.location.pathname || '/';
    const match = path.match(/^\/urun\/([^/?#]+)/i);

    if (match) {
      const rawId = decodeURIComponent(match[1]);
      await showProductDetailView(rawId);
    } else {
      showHomeView();
    }
  }

  function navigateHome() {
    if (window.location.pathname !== '/') {
      window.history.pushState({ view: 'home' }, '', '/');
    }
    showHomeView();
    applyCategoryFilter('Tümü', false);
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  function navigateToCategory(category) {
    if (window.location.pathname !== '/') {
      window.history.pushState({ view: 'home', category }, '', '/#store');
    }
    showHomeView();
    applyCategoryFilter(category, true);
  }

  function navigateToProduct(productId) {
    const canonicalId = normalizeProductId(productId);
    const targetUrl = `/urun/${encodeURIComponent(canonicalId)}`;
    if (window.location.pathname !== targetUrl) {
      window.history.pushState({ view: 'pdp', id: canonicalId }, '', targetUrl);
    }
    showProductDetailView(canonicalId);
  }

  function showHomeView() {
    const home = document.getElementById('homeView');
    const pdp = document.getElementById('productDetailView');
    if (home) home.hidden = false;
    if (pdp) pdp.hidden = true;
    document.title = 'ZDES — Resmi Online Teknoloji Mağazası';
  }

  async function showProductDetailView(rawId) {
    const home = document.getElementById('homeView');
    const pdp = document.getElementById('productDetailView');
    if (home) home.hidden = true;
    if (pdp) pdp.hidden = false;

    const canonicalId = normalizeProductId(rawId);
    let product = State.allProducts.find((p) => p.id === canonicalId);

    if (!product) {
      try {
        const res = await fetch(`/api/urunler/${encodeURIComponent(canonicalId)}`);
        if (res.ok) {
          product = await res.json();
        }
      } catch {
        // Fallback below
      }
    }
    if (!product) {
      product = FALLBACK_CATALOG.find((p) => p.id === canonicalId);
    }

    if (!product) {
      renderProductNotFound(rawId);
      return;
    }

    State.pdpProduct = product;
    const saved = State.cardSelection[product.id];
    State.pdpColor = saved?.color || product.renkler?.[0] || 'Standart';
    State.pdpCapacity = saved?.capacity || product.kapasiteler?.[0] || 'Standart';

    document.title = `${product.ad} | ZDES`;
    renderProductDetailPage();
    window.scrollTo({ top: 0, behavior: 'auto' });
  }

  function renderProductNotFound(rawId) {
    const pdp = document.getElementById('productDetailView');
    if (!pdp) return;
    pdp.innerHTML = `
      <div class="pdp-info-panel" style="max-width:600px; margin:40px auto; text-align:center;">
        <h1 class="pdp-title">Ürün Bulunamadı</h1>
        <p class="pdp-detail-desc">"${escapeHtml(rawId)}" kodlu ürün ZDES kataloğunda bulunamadı.</p>
        <div>
          <a href="/" class="btn-primary" data-nav-home="true">Tüm Ürünlere Dön</a>
        </div>
      </div>
    `;
  }

  // =========================================================================
  // HOME CATALOG RENDERING & LIVE VARIANT INTERACTION
  // =========================================================================
  function applyCategoryFilter(category, shouldScroll) {
    State.activeCategory = category;

    // Sync navbar active links
    document.querySelectorAll('[data-nav-category]').forEach((a) => {
      const c = a.getAttribute('data-nav-category');
      if (a.closest('.store-nav-links')) {
        a.classList.toggle('active', c === category);
      }
    });

    // Sync catalog category pills
    document.querySelectorAll('[data-category-pill]').forEach((btn) => {
      const isMatch = btn.getAttribute('data-category-pill') === category;
      btn.classList.toggle('active', isMatch);
      btn.setAttribute('aria-pressed', isMatch ? 'true' : 'false');
    });

    const filtered =
      category === 'Tümü'
        ? State.allProducts
        : State.allProducts.filter((p) => (p.kategori || '').toLowerCase() === category.toLowerCase());

    renderProductGrid(filtered);

    if (shouldScroll) {
      document.getElementById('store')?.scrollIntoView({ behavior: 'smooth' });
    }
  }

  function renderProductGrid(products) {
    const grid = document.getElementById('productGrid');
    if (!grid) return;

    if (!products || products.length === 0) {
      grid.innerHTML = `
        <div class="checkout-section-card" style="grid-column:1/-1; text-align:center;">
          <p style="color:var(--color-text-muted);">Bu kategoride henüz ürün bulunmamaktadır.</p>
        </div>
      `;
      return;
    }

    grid.innerHTML = products
      .map((p) => {
        const sel = State.cardSelection[p.id] || {
          color: p.renkler?.[0] || 'Standart',
          capacity: p.kapasiteler?.[0] || 'Standart',
        };
        const imgUrl = getVariantImage(p, sel.color);
        const unitPrice = getVariantUnitPrice(p, sel.capacity);
        const monthly9 = unitPrice / 9;
        const colors = p.renkler || ['Standart'];
        const capacities = p.kapasiteler || ['Standart'];
        const stockCount = typeof p.stokAdedi === 'number' ? p.stokAdedi : 10;

        return `
          <article class="product-card" data-product-card="${escapeHtml(p.id)}">
            <a href="/urun/${encodeURIComponent(p.id)}" class="product-image-link" data-product-link="${escapeHtml(p.id)}" aria-label="${escapeHtml(p.ad)} ürün detayına git">
              <img src="${escapeHtml(imgUrl)}" alt="${escapeHtml(p.ad)} — ${escapeHtml(sel.color)}" class="product-image" loading="lazy">
            </a>

            <div class="product-meta-row">
              <span class="product-category-tag">${escapeHtml(p.kategori)}</span>
              <span class="stock-pill">
                <span class="stock-dot" aria-hidden="true"></span>
                <span>Stokta (${escapeHtml(stockCount)})</span>
              </span>
            </div>

            <a href="/urun/${encodeURIComponent(p.id)}" class="product-title-link" data-product-link="${escapeHtml(p.id)}">
              <h3 class="product-name">${escapeHtml(p.ad)}</h3>
            </a>
            <p class="product-description">${escapeHtml(p.aciklama)}</p>

            <div class="selector-block">
              <span class="selector-label">Renk: <strong data-card-color-label="${escapeHtml(p.id)}">${escapeHtml(sel.color)}</strong></span>
              <div class="color-swatches" role="group" aria-label="${escapeHtml(p.ad)} renk seçenekleri">
                ${colors
                  .map((c) => {
                    const isAct = c === sel.color;
                    const hex = COLOR_HEX_MAP[c] || '#64748b';
                    return `
                      <button type="button"
                              class="color-swatch-btn ${isAct ? 'active' : ''}"
                              data-card-color="${escapeHtml(p.id)}"
                              data-color-value="${escapeHtml(c)}"
                              aria-label="Renk seç: ${escapeHtml(c)}"
                              aria-pressed="${isAct ? 'true' : 'false'}"
                              title="${escapeHtml(c)}">
                        <span class="color-swatch-dot" style="background-color:${escapeHtml(hex)};" aria-hidden="true"></span>
                      </button>
                    `;
                  })
                  .join('')}
              </div>
            </div>

            <div class="selector-block">
              <span class="selector-label">Kapasite:</span>
              <div class="capacity-buttons" role="group" aria-label="${escapeHtml(p.ad)} kapasite seçenekleri">
                ${capacities
                  .map((cap) => {
                    const isAct = cap === sel.capacity;
                    const delta = getVariantDelta(p, cap);
                    const deltaTag = delta > 0 ? `<span class="capacity-delta">+${escapeHtml(delta.toLocaleString('tr-TR'))} TL</span>` : '';
                    return `
                      <button type="button"
                              class="capacity-btn ${isAct ? 'active' : ''}"
                              data-card-capacity="${escapeHtml(p.id)}"
                              data-capacity-value="${escapeHtml(cap)}"
                              aria-pressed="${isAct ? 'true' : 'false'}">
                        ${escapeHtml(cap)}${deltaTag}
                      </button>
                    `;
                  })
                  .join('')}
              </div>
            </div>

            <div class="product-price-row">
              <div>
                <div class="price-display" data-card-price="${escapeHtml(p.id)}">${escapeHtml(formatTL(unitPrice))}</div>
                <div class="installment-subtext" data-card-inst="${escapeHtml(p.id)}">9 taksite kadar ${escapeHtml(formatTL(monthly9))} / ay</div>
              </div>
              <a href="/urun/${encodeURIComponent(p.id)}" class="card-detail-link" data-product-link="${escapeHtml(p.id)}">
                Ürünü İncele &rsaquo;
              </a>
              <div class="card-actions-row">
                <button type="button" class="btn-primary" data-card-add="${escapeHtml(p.id)}">Sepete Ekle</button>
                <button type="button" class="btn-dark" data-card-express="${escapeHtml(p.id)}">Hemen Al</button>
              </div>
            </div>
          </article>
        `;
      })
      .join('');

    bindProductCardEvents(grid);
  }

  function bindProductCardEvents(grid) {
    grid.querySelectorAll('[data-card-color]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const pid = btn.getAttribute('data-card-color');
        const color = btn.getAttribute('data-color-value');
        const product = State.allProducts.find((p) => p.id === pid);
        if (!product || !color) return;

        State.cardSelection[pid] = { ...State.cardSelection[pid], color };
        const card = grid.querySelector(`[data-product-card="${CSS.escape(pid)}"]`);
        if (!card) return;

        card.querySelectorAll('[data-card-color]').forEach((b) => {
          const active = b.getAttribute('data-color-value') === color;
          b.classList.toggle('active', active);
          b.setAttribute('aria-pressed', active ? 'true' : 'false');
        });
        const lbl = card.querySelector(`[data-card-color-label="${CSS.escape(pid)}"]`);
        if (lbl) lbl.textContent = color;
        const img = card.querySelector('.product-image');
        if (img) {
          img.src = getVariantImage(product, color);
          img.alt = `${product.ad} — ${color}`;
        }
      });
    });

    grid.querySelectorAll('[data-card-capacity]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const pid = btn.getAttribute('data-card-capacity');
        const capacity = btn.getAttribute('data-capacity-value');
        const product = State.allProducts.find((p) => p.id === pid);
        if (!product || !capacity) return;

        State.cardSelection[pid] = { ...State.cardSelection[pid], capacity };
        const card = grid.querySelector(`[data-product-card="${CSS.escape(pid)}"]`);
        if (!card) return;

        card.querySelectorAll('[data-card-capacity]').forEach((b) => {
          const active = b.getAttribute('data-capacity-value') === capacity;
          b.classList.toggle('active', active);
          b.setAttribute('aria-pressed', active ? 'true' : 'false');
        });
        const unitPrice = getVariantUnitPrice(product, capacity);
        const priceEl = card.querySelector(`[data-card-price="${CSS.escape(pid)}"]`);
        if (priceEl) priceEl.textContent = formatTL(unitPrice);
        const instEl = card.querySelector(`[data-card-inst="${CSS.escape(pid)}"]`);
        if (instEl) instEl.textContent = `9 taksite kadar ${formatTL(unitPrice / 9)} / ay`;
      });
    });

    grid.querySelectorAll('[data-card-add]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const pid = btn.getAttribute('data-card-add');
        const product = State.allProducts.find((p) => p.id === pid);
        if (!product) return;
        const sel = State.cardSelection[pid] || {};
        addToBag(product, sel.color || product.renkler?.[0] || 'Standart', sel.capacity || product.kapasiteler?.[0] || 'Standart');
      });
    });

    grid.querySelectorAll('[data-card-express]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const pid = btn.getAttribute('data-card-express');
        const product = State.allProducts.find((p) => p.id === pid);
        if (!product) return;
        const sel = State.cardSelection[pid] || {};
        startExpressBuy(product, sel.color || product.renkler?.[0] || 'Standart', sel.capacity || product.kapasiteler?.[0] || 'Standart');
      });
    });
  }

  // =========================================================================
  // DEDICATED PRODUCT DETAIL PAGE (/urun/{id}) RENDERING
  // =========================================================================
  function renderProductDetailPage() {
    const pdp = document.getElementById('productDetailView');
    const product = State.pdpProduct;
    if (!pdp || !product) return;

    const imgUrl = getVariantImage(product, State.pdpColor);
    const unitPrice = getVariantUnitPrice(product, State.pdpCapacity);
    const vatInfo = computeInclusiveVat(unitPrice);
    const colors = product.renkler || ['Standart'];
    const capacities = product.kapasiteler || ['Standart'];
    const specs = product.teknikOzellikler || {};
    const stockCount = typeof product.stokAdedi === 'number' ? product.stokAdedi : 10;
    const related = State.allProducts.filter((x) => x.id !== product.id).slice(0, 3);

    pdp.innerHTML = `
      <div class="pdp-topbar">
        <nav class="pdp-breadcrumb" aria-label="Sayfa konumu">
          <a href="/" data-nav-home="true">ZDES</a>
          <span aria-hidden="true">/</span>
          <a href="/#store" data-nav-category="${escapeHtml(product.kategori)}">${escapeHtml(product.kategori)}</a>
          <span aria-hidden="true">/</span>
          <span aria-current="page" style="color:var(--color-text); font-weight:600;">${escapeHtml(product.ad)}</span>
        </nav>
        <a href="/" class="btn-secondary" data-nav-home="true">&larr; Tüm Ürünlere Dön</a>
      </div>

      <div class="pdp-layout">
        <!-- Studio Visual Showcase -->
        <div class="pdp-gallery-card">
          <div class="pdp-stage">
            <img id="pdpMainImage" src="${escapeHtml(imgUrl)}" alt="${escapeHtml(product.ad)} — ${escapeHtml(State.pdpColor)}">
          </div>
          ${
            colors.length > 1
              ? `
            <div class="pdp-thumbs" role="group" aria-label="Renk önizlemeleri">
              ${colors
                .map((c) => {
                  const active = c === State.pdpColor;
                  const thumbSrc = getVariantImage(product, c);
                  return `
                    <button type="button"
                            class="pdp-thumb-btn ${active ? 'active' : ''}"
                            data-pdp-color="${escapeHtml(c)}"
                            aria-pressed="${active ? 'true' : 'false'}">
                      <img src="${escapeHtml(thumbSrc)}" alt="${escapeHtml(c)}">
                      <span>${escapeHtml(c)}</span>
                    </button>
                  `;
                })
                .join('')}
            </div>
          `
              : ''
          }
        </div>

        <!-- Product Configuration & Actions -->
        <div class="pdp-info-panel">
          <div>
            <div class="product-meta-row">
              <span class="product-category-tag">${escapeHtml(product.kategori)}</span>
              <span class="stock-pill">
                <span class="stock-dot" aria-hidden="true"></span>
                <span>Stokta · ${escapeHtml(stockCount)} adet hazır</span>
              </span>
            </div>
            <h1 class="pdp-title">${escapeHtml(product.ad)}</h1>
            <p class="pdp-detail-desc" style="margin-top:10px;">
              ${escapeHtml(product.detayAciklama || product.aciklama)}
            </p>
          </div>

          <div class="pdp-price-card">
            <div id="pdpPriceDisplay" class="pdp-price-value">${escapeHtml(formatTL(unitPrice))}</div>
            <p id="pdpVatNote" class="pdp-price-note tabular-nums">
              KDV (%20) dahil fiyat · KDV tutarı: ${escapeHtml(formatTL(vatInfo.kdvTutari))} · Ücretsiz standart kargo
            </p>
          </div>

          <div class="selector-block" style="margin-bottom:0;">
            <span class="selector-label">Renk Seçimi: <strong id="pdpColorLabel">${escapeHtml(State.pdpColor)}</strong></span>
            <div class="color-swatches" role="group" aria-label="Ürün rengi">
              ${colors
                .map((c) => {
                  const active = c === State.pdpColor;
                  const hex = COLOR_HEX_MAP[c] || '#64748b';
                  return `
                    <button type="button"
                            class="color-swatch-btn ${active ? 'active' : ''}"
                            data-pdp-color="${escapeHtml(c)}"
                            aria-label="Renk seç: ${escapeHtml(c)}"
                            aria-pressed="${active ? 'true' : 'false'}"
                            title="${escapeHtml(c)}">
                      <span class="color-swatch-dot" style="background-color:${escapeHtml(hex)};" aria-hidden="true"></span>
                    </button>
                  `;
                })
                .join('')}
            </div>
          </div>

          <div class="selector-block" style="margin-bottom:0;">
            <span class="selector-label">Kapasite / Varyant Seçimi:</span>
            <div class="capacity-buttons" role="group" aria-label="Kapasite seçenekleri">
              ${capacities
                .map((cap) => {
                  const active = cap === State.pdpCapacity;
                  const delta = getVariantDelta(product, cap);
                  const deltaText = delta > 0 ? `<span class="capacity-delta">+${escapeHtml(delta.toLocaleString('tr-TR'))} TL</span>` : '';
                  return `
                    <button type="button"
                            class="capacity-btn ${active ? 'active' : ''}"
                            data-pdp-capacity="${escapeHtml(cap)}"
                            aria-pressed="${active ? 'true' : 'false'}">
                      ${escapeHtml(cap)}${deltaText}
                    </button>
                  `;
                })
                .join('')}
            </div>
          </div>

          <div class="pdp-cta-row">
            <button type="button" id="btnPdpAddToBag" class="btn-primary" style="min-height:48px;">Sepete Ekle</button>
            <button type="button" id="btnPdpExpressBuy" class="btn-dark" style="min-height:48px;">Hemen Al (Tek Ürün)</button>
          </div>

          <!-- 1 / 3 / 6 / 9 Installment Table -->
          <div class="pdp-installments">
            <h2 class="pdp-sub-heading">Enkasa Kart Combo Taksit Tablosu</h2>
            <table class="installment-table">
              <thead>
                <tr>
                  <th scope="col">Taksit</th>
                  <th scope="col">Aylık Ödeme</th>
                  <th scope="col">Toplam</th>
                </tr>
              </thead>
              <tbody id="pdpInstallmentRows">
                ${buildInstallmentTableRows(unitPrice)}
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <!-- Technical Specifications -->
      <section class="pdp-specs-section" aria-labelledby="pdpSpecsHeading">
        <h2 id="pdpSpecsHeading" class="store-title" style="font-size:24px;">Teknik Özellikler</h2>
        <dl class="specs-grid">
          ${Object.entries(specs)
            .map(
              ([k, v]) => `
            <div class="spec-item">
              <dt>${escapeHtml(k)}</dt>
              <dd>${escapeHtml(v)}</dd>
            </div>
          `
            )
            .join('')}
        </dl>
      </section>

      <!-- Related Products -->
      ${
        related.length > 0
          ? `
        <section class="pdp-related-section" aria-labelledby="pdpRelatedHeading">
          <h2 id="pdpRelatedHeading" class="store-title" style="font-size:24px;">Diğer ZDES Ürünleri</h2>
          <div class="related-grid">
            ${related
              .map(
                (r) => `
              <a href="/urun/${encodeURIComponent(r.id)}" class="related-card" data-product-link="${escapeHtml(r.id)}">
                <img src="${escapeHtml(r.resimUrl)}" alt="${escapeHtml(r.ad)}" loading="lazy">
                <div>
                  <div class="related-card-title">${escapeHtml(r.ad)}</div>
                  <div class="related-card-price">${escapeHtml(formatTL(r.birimFiyat))}</div>
                </div>
              </a>
            `
              )
              .join('')}
          </div>
        </section>
      `
          : ''
      }
    `;

    bindPdpEvents(pdp);
  }

  function buildInstallmentTableRows(total) {
    return [1, 3, 6, 9]
      .map((count) => {
        const label = count === 1 ? 'Tek Çekim' : `${count} Taksit`;
        return `
          <tr>
            <td><strong>${escapeHtml(label)}</strong></td>
            <td>${escapeHtml(formatTL(total / count))}</td>
            <td>${escapeHtml(formatTL(total))}</td>
          </tr>
        `;
      })
      .join('');
  }

  function bindPdpEvents(pdp) {
    const product = State.pdpProduct;
    if (!product) return;

    pdp.querySelectorAll('[data-pdp-color]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const color = btn.getAttribute('data-pdp-color');
        if (!color) return;
        State.pdpColor = color;
        State.cardSelection[product.id] = { ...State.cardSelection[product.id], color };

        pdp.querySelectorAll('[data-pdp-color]').forEach((b) => {
          const active = b.getAttribute('data-pdp-color') === color;
          b.classList.toggle('active', active);
          b.setAttribute('aria-pressed', active ? 'true' : 'false');
        });

        const img = document.getElementById('pdpMainImage');
        if (img) {
          img.src = getVariantImage(product, color);
          img.alt = `${product.ad} — ${color}`;
        }
        const lbl = document.getElementById('pdpColorLabel');
        if (lbl) lbl.textContent = color;
      });
    });

    pdp.querySelectorAll('[data-pdp-capacity]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const capacity = btn.getAttribute('data-pdp-capacity');
        if (!capacity) return;
        State.pdpCapacity = capacity;
        State.cardSelection[product.id] = { ...State.cardSelection[product.id], capacity };

        pdp.querySelectorAll('[data-pdp-capacity]').forEach((b) => {
          const active = b.getAttribute('data-pdp-capacity') === capacity;
          b.classList.toggle('active', active);
          b.setAttribute('aria-pressed', active ? 'true' : 'false');
        });

        const unitPrice = getVariantUnitPrice(product, capacity);
        const vat = computeInclusiveVat(unitPrice);
        const priceEl = document.getElementById('pdpPriceDisplay');
        if (priceEl) priceEl.textContent = formatTL(unitPrice);
        const vatEl = document.getElementById('pdpVatNote');
        if (vatEl) {
          vatEl.textContent = `KDV (%20) dahil fiyat · KDV tutarı: ${formatTL(vat.kdvTutari)} · Ücretsiz standart kargo`;
        }
        const rowsEl = document.getElementById('pdpInstallmentRows');
        if (rowsEl) rowsEl.innerHTML = buildInstallmentTableRows(unitPrice);
      });
    });

    document.getElementById('btnPdpAddToBag')?.addEventListener('click', () => {
      addToBag(product, State.pdpColor, State.pdpCapacity);
    });

    document.getElementById('btnPdpExpressBuy')?.addEventListener('click', () => {
      startExpressBuy(product, State.pdpColor, State.pdpCapacity);
    });
  }

  // =========================================================================
  // SHOPPING BAG & SERVER CART CALCULATION (/api/sepet/hesapla)
  // =========================================================================
  function saveBag() {
    try {
      localStorage.setItem('zdes_bag_v3', JSON.stringify(State.bag));
    } catch {
      // Ignore quota errors
    }
  }

  function updateBagBadge() {
    const badge = document.getElementById('bagBadgeCount');
    const totalCount = State.bag.reduce((sum, item) => sum + item.qty, 0);
    if (!badge) return;
    badge.textContent = String(totalCount);
    badge.classList.toggle('empty', totalCount === 0);
  }

  function addToBag(product, color, capacity) {
    const unitPrice = getVariantUnitPrice(product, capacity);
    const imgUrl = getVariantImage(product, color);

    const existing = State.bag.find(
      (item) => item.id === product.id && item.color === color && item.capacity === capacity
    );
    if (existing) {
      existing.qty += 1;
      existing.birimFiyat = unitPrice;
      existing.resimUrl = imgUrl;
    } else {
      State.bag.push({
        id: product.id,
        ad: product.ad,
        birimFiyat: unitPrice,
        resimUrl: imgUrl,
        color,
        capacity,
        qty: 1,
      });
    }

    saveBag();
    updateBagBadge();
    showToast(`${product.ad} (${capacity}) sepetinize eklendi.`);
    toggleBagDrawer(true);
  }

  // Clean express single-item checkout: NEVER mutates or mixes existing bag items!
  function startExpressBuy(product, color, capacity) {
    State.expressItem = {
      id: product.id,
      ad: product.ad,
      birimFiyat: getVariantUnitPrice(product, capacity),
      resimUrl: getVariantImage(product, color),
      color,
      capacity,
      qty: 1,
    };
    openCheckoutView('express');
  }

  function toggleBagDrawer(open) {
    const overlay = document.getElementById('bagDrawerOverlay');
    if (!overlay) return;
    if (open) {
      openDialog(overlay);
      renderBagItems();
    } else {
      closeDialog(overlay);
    }
  }

  async function calculateItemsOnServer(itemsList) {
    const apiPayload = {
      kalemler: itemsList.map((i) => ({
        urunId: i.id,
        adet: i.qty,
        seciliRenk: i.color,
        seciliKapasite: i.capacity,
      })),
    };

    try {
      const res = await fetch('/api/sepet/hesapla', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(apiPayload),
      });
      if (res.ok) {
        const data = await res.json();
        return {
          araToplam: Number(data.araToplam || 0),
          kdvTutari: Number(data.kdvTutari || 0),
          netToplam: Number(data.netToplam || 0),
        };
      }
    } catch {
      // Fallback to exact client-side mirror math
    }

    const rawNet = itemsList.reduce((sum, i) => sum + Number(i.birimFiyat || 0) * Number(i.qty || 1), 0);
    return computeInclusiveVat(rawNet);
  }

  async function renderBagItems() {
    const container = document.getElementById('bagItemsList');
    const subtotalText = document.getElementById('bagSubtotalText');
    const vatText = document.getElementById('bagVatText');
    const totalText = document.getElementById('bagTotalText');
    const proceedBtn = document.getElementById('btnProceedCheckout');
    if (!container) return;

    if (State.bag.length === 0) {
      container.innerHTML = `
        <div class="bag-empty-state">
          <h3 style="font-size:18px; font-weight:700; color:var(--color-text); margin-bottom:8px;">Sepetiniz Boş</h3>
          <p style="font-size:14px;">ZPhone, ZBook ve diğer ZDES ürünlerini inceleyebilirsiniz.</p>
        </div>
      `;
      if (subtotalText) subtotalText.textContent = '0,00 TL';
      if (vatText) vatText.textContent = '0,00 TL';
      if (totalText) totalText.textContent = '0,00 TL';
      if (proceedBtn) proceedBtn.disabled = true;
      return;
    }

    if (proceedBtn) proceedBtn.disabled = false;

    container.innerHTML = State.bag
      .map(
        (item, idx) => `
      <div class="bag-item-card">
        <img src="${escapeHtml(item.resimUrl)}" alt="${escapeHtml(item.ad)}" class="bag-item-image">
        <div class="bag-item-details">
          <span class="bag-item-title">${escapeHtml(item.ad)}</span>
          <span class="bag-item-meta">${escapeHtml(item.color)} · ${escapeHtml(item.capacity)}</span>
          <span class="bag-item-price">${escapeHtml(formatTL(item.birimFiyat * item.qty))}</span>
          <div class="bag-item-actions">
            <div class="qty-controls">
              <button type="button" class="qty-btn" data-qty-dec="${idx}" aria-label="${escapeHtml(item.ad)} adetini azalt">&minus;</button>
              <span class="qty-value">${escapeHtml(item.qty)}</span>
              <button type="button" class="qty-btn" data-qty-inc="${idx}" aria-label="${escapeHtml(item.ad)} adetini artır">&plus;</button>
            </div>
            <button type="button" class="btn-remove-item" data-qty-remove="${idx}">Kaldır</button>
          </div>
        </div>
      </div>
    `
      )
      .join('');

    container.querySelectorAll('[data-qty-dec]').forEach((b) => {
      b.addEventListener('click', () => updateItemQty(Number(b.getAttribute('data-qty-dec')), -1));
    });
    container.querySelectorAll('[data-qty-inc]').forEach((b) => {
      b.addEventListener('click', () => updateItemQty(Number(b.getAttribute('data-qty-inc')), 1));
    });
    container.querySelectorAll('[data-qty-remove]').forEach((b) => {
      b.addEventListener('click', () => removeItemFromBag(Number(b.getAttribute('data-qty-remove'))));
    });

    const totals = await calculateItemsOnServer(State.bag);
    if (subtotalText) subtotalText.textContent = formatTL(totals.araToplam);
    if (vatText) vatText.textContent = formatTL(totals.kdvTutari);
    if (totalText) totalText.textContent = formatTL(totals.netToplam);
  }

  function updateItemQty(index, delta) {
    if (!State.bag[index]) return;
    State.bag[index].qty += delta;
    if (State.bag[index].qty <= 0) {
      State.bag.splice(index, 1);
    }
    saveBag();
    updateBagBadge();
    renderBagItems();
  }

  function removeItemFromBag(index) {
    State.bag.splice(index, 1);
    saveBag();
    updateBagBadge();
    renderBagItems();
  }

  // =========================================================================
  // CHECKOUT VIEW (No forced card overwrite!)
  // =========================================================================
  function getActiveCheckoutItems() {
    if (State.checkoutMode === 'express' && State.expressItem) {
      return [State.expressItem];
    }
    return State.bag;
  }

  async function openCheckoutView(mode = 'bag') {
    State.checkoutMode = mode;
    const items = getActiveCheckoutItems();
    if (items.length === 0) {
      showToast('Sepetiniz boş. Lütfen önce ürün ekleyiniz.', true);
      return;
    }

    if (mode === 'bag') {
      toggleBagDrawer(false);
    }

    const modeBadge = document.getElementById('checkoutModeBadge');
    if (modeBadge) {
      modeBadge.textContent = mode === 'express' ? 'Hızlı Tek Ürün Ödemesi' : 'Sepet Ödemesi';
    }

    const overlay = document.getElementById('checkoutViewOverlay');
    openDialog(overlay);
    await renderCheckoutSummary();
  }

  function closeCheckoutView() {
    closeDialog(document.getElementById('checkoutViewOverlay'));
  }

  async function renderCheckoutSummary() {
    const items = getActiveCheckoutItems();
    const container = document.getElementById('checkoutSummaryItems');
    const subtotalEl = document.getElementById('checkoutSubtotal');
    const vatEl = document.getElementById('checkoutVat');
    const totalEl = document.getElementById('checkoutTotal');

    if (container) {
      container.innerHTML = items
        .map(
          (i) => `
        <div class="checkout-summary-item">
          <div>
            <strong>${escapeHtml(i.ad)}</strong>
            <span class="checkout-summary-item-meta">${escapeHtml(i.color)} · ${escapeHtml(i.capacity)} · ${escapeHtml(i.qty)} adet</span>
          </div>
          <strong class="tabular-nums">${escapeHtml(formatTL(i.birimFiyat * i.qty))}</strong>
        </div>
      `
        )
        .join('');
    }

    const totals = await calculateItemsOnServer(items);
    State.checkoutTotals = totals;

    if (subtotalEl) subtotalEl.textContent = formatTL(totals.araToplam);
    if (vatEl) vatEl.textContent = formatTL(totals.kdvTutari);
    if (totalEl) totalEl.textContent = formatTL(totals.netToplam);

    renderInstallmentOptions(totals.netToplam);
    updateInstallmentLabel();
  }

  function onCardNumberInput(input) {
    const val = (input.value || '').replace(/\D/g, '').slice(0, 16);
    input.value = val.replace(/(\d{4})(?=\d)/g, '$1 ');
    detectCardBrand(val);
  }

  function onExpiryInput(input) {
    const val = (input.value || '').replace(/\D/g, '').slice(0, 4);
    input.value = val.length >= 2 ? `${val.slice(0, 2)}/${val.slice(2)}` : val;
  }

  function detectCardBrand(digits) {
    const badge = document.getElementById('cardBadge');
    const installmentBox = document.getElementById('installmentBox');
    if (!badge || !installmentBox) return;

    if (digits.startsWith('9998')) {
      badge.style.display = 'inline-flex';
      badge.className = 'card-detection-badge badge-enkasa-debit';
      badge.textContent = 'Enkasa Kart Debit (Banka Kartı) — Vadesiz Hesaptan Tek Çekim';
      installmentBox.classList.remove('visible');
      State.selectedInstallment = 1;
      updateInstallmentLabel();
    } else if (digits.startsWith('9999')) {
      badge.style.display = 'inline-flex';
      badge.className = 'card-detection-badge badge-enkasa-combo';
      badge.textContent = 'Enkasa Kart Combo (Kredi Kartı) — 1/3/6/9 Taksit Destekli';
      installmentBox.classList.add('visible');
    } else if (digits.length >= 4) {
      badge.style.display = 'inline-flex';
      badge.className = 'card-detection-badge badge-enkasa-debit';
      badge.textContent = 'Standart Ödeme Kartı — Tek Çekim';
      installmentBox.classList.remove('visible');
      State.selectedInstallment = 1;
      updateInstallmentLabel();
    } else {
      badge.style.display = 'none';
      installmentBox.classList.remove('visible');
    }
  }

  function fillDemoCard(number, holder, expiry, cvv) {
    const numInput = document.getElementById('cardInputNumber');
    const holderInput = document.getElementById('cardInputHolder');
    const expInput = document.getElementById('cardInputExpiry');
    const cvvInput = document.getElementById('cardInputCvv');
    if (!numInput) return;

    numInput.value = number;
    onCardNumberInput(numInput);
    if (holderInput) holderInput.value = holder;
    if (expInput) expInput.value = expiry;
    if (cvvInput) cvvInput.value = cvv;
    showToast('Demo kart bilgileri forma aktarıldı.');
  }

  function clearCardForm() {
    ['cardInputNumber', 'cardInputHolder', 'cardInputExpiry', 'cardInputCvv'].forEach((id) => {
      const el = document.getElementById(id);
      if (el) el.value = '';
    });
    detectCardBrand('');
    State.selectedInstallment = 1;
    updateInstallmentLabel();
  }

  function renderInstallmentOptions(total) {
    const grid = document.getElementById('installmentGrid');
    if (!grid) return;

    const options = [1, 3, 6, 9];
    grid.innerHTML = options
      .map((count) => {
        const selected = State.selectedInstallment === count;
        const label = count === 1 ? 'Tek Çekim' : `${count} Taksit`;
        return `
          <button type="button"
                  class="installment-option-btn ${selected ? 'selected' : ''}"
                  data-installment="${count}"
                  aria-pressed="${selected ? 'true' : 'false'}">
            <span class="installment-count">${escapeHtml(label)}</span>
            <span class="installment-amount">${escapeHtml(formatTL(total / count))} / ay</span>
          </button>
        `;
      })
      .join('');

    grid.querySelectorAll('[data-installment]').forEach((btn) => {
      btn.addEventListener('click', () => {
        State.selectedInstallment = Number(btn.getAttribute('data-installment')) || 1;
        grid.querySelectorAll('[data-installment]').forEach((b) => {
          const isSel = Number(b.getAttribute('data-installment')) === State.selectedInstallment;
          b.classList.toggle('selected', isSel);
          b.setAttribute('aria-pressed', isSel ? 'true' : 'false');
        });
        updateInstallmentLabel();
      });
    });
  }

  function updateInstallmentLabel() {
    const el = document.getElementById('checkoutInstallmentText');
    if (!el) return;
    el.textContent = State.selectedInstallment === 1 ? 'Tek Çekim' : `${State.selectedInstallment} Taksit`;
  }

  // =========================================================================
  // 3D SECURE 2.0 PAYMENT FLOW (/api/sanalpos/3ds-baslat & /3ds-dogrula)
  // =========================================================================
  async function start3DSecurePayment() {
    const rawCard = (document.getElementById('cardInputNumber')?.value || '').replace(/\s/g, '');
    const holder = (document.getElementById('cardInputHolder')?.value || '').trim();
    const expiry = (document.getElementById('cardInputExpiry')?.value || '').trim();
    const cvv = (document.getElementById('cardInputCvv')?.value || '').trim();

    if (rawCard.length !== 16 || !/^\d{16}$/.test(rawCard)) {
      showToast('Lütfen geçerli 16 haneli kart numaranızı giriniz.', true);
      return;
    }
    if (!holder) {
      showToast('Kart üzerindeki ismi giriniz.', true);
      return;
    }
    if (!/^\d{2}\/\d{2}$/.test(expiry)) {
      showToast('Son kullanma tarihini AA/YY formatında giriniz (Örn: 12/30).', true);
      return;
    }
    const [expMonth, expYear] = expiry.split('/').map(Number);
    if (expMonth < 1 || expMonth > 12) {
      showToast('Geçerli bir son kullanma ayı (01-12) giriniz.', true);
      return;
    }
    if (!/^\d{3}$/.test(cvv)) {
      showToast('3 haneli CVV güvenlik kodunu giriniz.', true);
      return;
    }

    const items = getActiveCheckoutItems();
    if (items.length === 0) {
      showToast('Ödeme yapılacak ürün bulunamadı.', true);
      return;
    }

    const totalAmount = State.checkoutTotals.netToplam;
    const orderNo = 'ZDES-TR-' + Date.now().toString().slice(-8);
    const taksitSayisi = rawCard.startsWith('9999') ? State.selectedInstallment : 1;

    const btn = document.getElementById('btnStart3DS');
    if (btn) {
      btn.disabled = true;
      btn.textContent = 'Enkasa Pay 3D Secure Oturumu Başlatılıyor...';
    }

    const payload = {
      kartNumarasi: rawCard,
      kartSahibi: holder,
      sonKullanmaAy: expMonth,
      sonKullanmaYil: 2000 + (expYear % 100),
      cvv,
      tutar: totalAmount,
      taksitSayisi,
      siparisNo: orderNo,
      siparisAciklamasi: `ZDES (${items.length} kalem)`,
      kalemler: items.map((i) => ({
        urunId: i.id,
        adet: i.qty,
        seciliRenk: i.color,
        seciliKapasite: i.capacity,
      })),
    };

    try {
      const res = await fetch('/api/sanalpos/3ds-baslat', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
      });

      const data = await res.json().catch(() => ({}));
      if (btn) {
        btn.disabled = false;
        btn.textContent = 'Enkasa Pay 3D Secure ile Güvenli Öde';
      }

      if (!res.ok || !data.basarili) {
        showToast(data.hataMesaji || data.mesaj || 'Ödeme başlatılamadı. Kart bilgilerinizi kontrol ediniz.', true);
        return;
      }

      // Only accept development demo OTP if explicitly returned by server
      const serverDemoOtp = data.demoOtpKodu || data.simulasyonSmsKodu || data.otpKoduSimulasyon || null;

      open3DSModal({
        islemId: data.islemId,
        amount: typeof data.dogrulanmisTutar === 'number' ? data.dogrulanmisTutar : totalAmount,
        installment: taksitSayisi,
        orderNo,
        maskedPhone: data.maskeliTelefon || '05** *** ** **',
        demoOtp: serverDemoOtp,
        remainingSeconds: Number(data.kalanSureSaniye) || 180,
        cardNum: rawCard,
        itemsSnapshot: items.map((x) => ({ ...x })),
      });
    } catch {
      if (btn) {
        btn.disabled = false;
        btn.textContent = 'Enkasa Pay 3D Secure ile Güvenli Öde';
      }
      showToast('Enkasa Pay Sanal POS sunucusuna ulaşılamadı. Lütfen tekrar deneyiniz.', true);
    }
  }

  function open3DSModal(opts) {
    State.current3DS = {
      islemId: opts.islemId,
      demoOtp: opts.demoOtp,
      timerInterval: null,
      remainingSeconds: opts.remainingSeconds || 180,
      remainingAttempts: 3,
      orderNo: opts.orderNo,
      amount: opts.amount,
      installment: opts.installment || 1,
      cardNum: opts.cardNum,
      sourceType: opts.cardNum.startsWith('9998')
        ? 'Enkasa Kart Debit (Vadesiz Hesap)'
        : 'Enkasa Kart Combo (Kredi Kartı Limiti)',
      itemsSnapshot: opts.itemsSnapshot || [],
    };

    const amtEl = document.getElementById('modal3dsAmount');
    const instEl = document.getElementById('modal3dsInstallment');
    const phoneEl = document.getElementById('modal3dsPhone');
    const attEl = document.getElementById('attemptsText');
    if (amtEl) amtEl.textContent = formatTL(opts.amount);
    if (instEl) instEl.textContent = opts.installment > 1 ? `${opts.installment} Taksit` : 'Tek Çekim';
    if (phoneEl) phoneEl.textContent = opts.maskedPhone;
    if (attEl) attEl.textContent = 'Kalan Hak: 3';

    document.querySelectorAll('.otp-digit-box').forEach((b) => {
      b.value = '';
    });

    openDialog(document.getElementById('modal3DS'));

    if (opts.demoOtp) {
      triggerDevSmsPush(opts.demoOtp, opts.amount);
    }

    startCountdownTimer(opts.remainingSeconds || 180);
  }

  function triggerDevSmsPush(code, amount) {
    const push = document.getElementById('devSmsPush');
    const msgEl = document.getElementById('pushMessageText');
    if (!push || !msgEl) return;

    msgEl.innerHTML = `ZDES <strong>${escapeHtml(formatTL(amount))}</strong> işleminiz için 3D Secure kodunuz: <strong style="color:#6ee7b7;">${escapeHtml(code)}</strong>`;
    push.classList.add('active');
    push.setAttribute('aria-hidden', 'false');

    window.setTimeout(() => {
      push.classList.remove('active');
      push.setAttribute('aria-hidden', 'true');
    }, 15000);
  }

  function pasteSmsOtpCode() {
    const code = State.current3DS.demoOtp;
    if (!code) return;
    const boxes = document.querySelectorAll('.otp-digit-box');
    for (let i = 0; i < 6 && i < code.length; i++) {
      if (boxes[i]) boxes[i].value = code[i];
    }
    const push = document.getElementById('devSmsPush');
    if (push) {
      push.classList.remove('active');
      push.setAttribute('aria-hidden', 'true');
    }
    showToast('SMS doğrulama kodu alanlara aktarıldı.');
    boxes[5]?.focus();
  }

  function startCountdownTimer(totalSeconds) {
    if (State.current3DS.timerInterval) clearInterval(State.current3DS.timerInterval);

    const bar = document.getElementById('countdownBar');
    const text = document.getElementById('countdownText');
    State.current3DS.remainingSeconds = totalSeconds;
    if (bar) bar.style.width = '100%';
    if (text) text.textContent = `Kalan Süre: ${totalSeconds} sn`;

    State.current3DS.timerInterval = window.setInterval(() => {
      State.current3DS.remainingSeconds -= 1;
      const sec = State.current3DS.remainingSeconds;
      if (bar) bar.style.width = `${Math.max(0, (sec / totalSeconds) * 100)}%`;
      if (text) text.textContent = `Kalan Süre: ${Math.max(0, sec)} sn`;

      if (sec <= 0) {
        clearInterval(State.current3DS.timerInterval);
        close3DSModal();
        showToast('3D Secure oturum süresi doldu. Lütfen işlemi tekrar başlatınız.', true);
      }
    }, 1000);
  }

  function close3DSModal() {
    if (State.current3DS.timerInterval) clearInterval(State.current3DS.timerInterval);
    closeDialog(document.getElementById('modal3DS'));
    const push = document.getElementById('devSmsPush');
    if (push) {
      push.classList.remove('active');
      push.setAttribute('aria-hidden', 'true');
    }
  }

  async function verify3DSOtp() {
    const boxes = Array.from(document.querySelectorAll('.otp-digit-box'));
    const enteredCode = boxes.map((b) => b.value.trim()).join('');

    if (enteredCode.length !== 6) {
      showToast('Lütfen 6 haneli SMS kodunu eksiksiz giriniz.', true);
      return;
    }

    const btn = document.getElementById('btnVerify3DS');
    if (btn) {
      btn.disabled = true;
      btn.textContent = 'Doğrulanıyor ve Tahsil Ediliyor...';
    }

    try {
      const res = await fetch('/api/sanalpos/3ds-dogrula', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          islemId: State.current3DS.islemId,
          smsKodu: enteredCode,
        }),
      });

      const data = await res.json().catch(() => ({}));
      if (btn) {
        btn.disabled = false;
        btn.textContent = 'Onayla ve Tahsil Et';
      }

      if (!res.ok || !data.basarili) {
        State.current3DS.remainingAttempts = Math.max(0, State.current3DS.remainingAttempts - 1);
        const attEl = document.getElementById('attemptsText');
        if (attEl) attEl.textContent = `Kalan Hak: ${State.current3DS.remainingAttempts}`;

        if (State.current3DS.remainingAttempts <= 0) {
          close3DSModal();
          showToast(data.hataMesaji || '3 kez hatalı kod girildi. 3D Secure oturumu güvenlik nedeniyle iptal edildi.', true);
        } else {
          showToast(data.hataMesaji || `Hatalı SMS kodu. Kalan hak: ${State.current3DS.remainingAttempts}`, true);
        }
        return;
      }

      completeOrderSuccess(
        data.dekontNo || 'DEK-' + Date.now(),
        data.iadeToken || null
      );
    } catch {
      if (btn) {
        btn.disabled = false;
        btn.textContent = 'Onayla ve Tahsil Et';
      }
      showToast('Sunucu doğrulaması sırasında bağlantı hatası oluştu.', true);
    }
  }

  function completeOrderSuccess(dekontNo, iadeToken = null) {
    close3DSModal();
    closeCheckoutView();

    const order = {
      orderNo: State.current3DS.orderNo,
      dekontNo,
      iadeToken,
      amount: State.current3DS.amount,
      installment: State.current3DS.installment,
      date: new Date().toLocaleString('tr-TR'),
      items: State.current3DS.itemsSnapshot,
      cardMasked: `${State.current3DS.cardNum.slice(0, 4)} **** **** ${State.current3DS.cardNum.slice(-4)}`,
      sourceType: State.current3DS.sourceType,
      status: 'ONAYLANDI',
    };

    State.orders.unshift(order);
    try {
      localStorage.setItem('zdes_orders_v3', JSON.stringify(State.orders));
    } catch {
      // Ignore quota errors
    }

    // Clear bag ONLY if this was a bag checkout; preserve bag on express single-item checkout!
    if (State.checkoutMode === 'bag') {
      State.bag = [];
      saveBag();
      updateBagBadge();
    } else {
      State.expressItem = null;
    }

    const setTxt = (id, txt) => {
      const el = document.getElementById(id);
      if (el) el.textContent = txt;
    };
    setTxt('receiptOrderNo', order.orderNo);
    setTxt('receiptDekontNo', order.dekontNo);
    setTxt('receiptPaymentSource', order.sourceType);
    setTxt('receiptInstallment', order.installment > 1 ? `${order.installment} Taksit` : 'Tek Çekim');
    setTxt('receiptAmount', formatTL(order.amount));
    setTxt('receiptDate', order.date);

    openDialog(document.getElementById('orderSuccessModal'));
  }

  function closeOrderSuccessModal() {
    closeDialog(document.getElementById('orderSuccessModal'));
  }

  // =========================================================================
  // REFUND (/api/sanalpos/iade) & ORDER HISTORY
  // =========================================================================
  async function requestRefund(orderNo) {
    const targetOrder = orderNo ? State.orders.find((o) => o.orderNo === orderNo) : State.orders[0];
    if (!targetOrder) return;

    if (targetOrder.status === 'IADE_EDILDI') {
      showToast('Bu sipariş zaten iade edilmiştir.');
      return;
    }

    if (
      !window.confirm(
        `${formatTL(targetOrder.amount)} tutarındaki siparişinizi iptal edip Enkasa hesabınıza/kartınıza iade etmek istediğinize emin misiniz?`
      )
    ) {
      return;
    }

    const btn = document.getElementById('btnRefundOrder');
    if (btn) {
      btn.disabled = true;
      btn.textContent = 'İade İşleniyor...';
    }

    try {
      const res = await fetch('/api/sanalpos/iade', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          orijinalDekontNo: targetOrder.dekontNo,
          tutar: targetOrder.amount,
          iadeNedeni: 'Müşteri Cayma Hakkı (ZDES Online)',
          iadeToken: targetOrder.iadeToken || undefined,
        }),
      });

      const data = await res.json().catch(() => ({}));
      if (btn) {
        btn.disabled = false;
        btn.textContent = 'Siparişi İptal / İade Et';
      }

      if (res.ok && data.basarili) {
        targetOrder.status = 'IADE_EDILDI';
        localStorage.setItem('zdes_orders_v3', JSON.stringify(State.orders));
        showToast(`${formatTL(targetOrder.amount)} tutarındaki ödemeniz başarıyla iade edildi.`);
        closeOrderSuccessModal();
        openOrdersModal();
      } else {
        showToast(data.hataMesaji || 'İade gerçekleştirilemedi. Yetki veya işlem bilgilerini kontrol ediniz.', true);
      }
    } catch {
      if (btn) {
        btn.disabled = false;
        btn.textContent = 'Siparişi İptal / İade Et';
      }
      showToast('İade servisine bağlanılamadı.', true);
    }
  }

  function openOrdersModal() {
    const container = document.getElementById('ordersListContainer');
    if (!container) return;

    if (State.orders.length === 0) {
      container.innerHTML = `
        <div class="bag-empty-state">
          <h3 style="font-size:17px; font-weight:700; color:var(--color-text); margin-bottom:6px;">Henüz Siparişiniz Yok</h3>
          <p style="font-size:14px;">Enkasa Pay 3D Secure ile tamamladığınız siparişler burada listelenir.</p>
        </div>
      `;
    } else {
      container.innerHTML = State.orders
        .map(
          (o) => `
        <div class="order-history-card">
          <div class="tx-info-row">
            <strong class="tabular-nums">${escapeHtml(o.orderNo)}</strong>
            <span class="${o.status === 'IADE_EDILDI' ? 'badge-refunded' : 'badge-free-shipping'}">
              ${o.status === 'IADE_EDILDI' ? 'İADE EDİLDİ' : 'ONAYLANDI'}
            </span>
          </div>
          <div style="font-size:13px; color:var(--color-text-muted);" class="tabular-nums">
            ${escapeHtml(o.date)} · Dekont: <strong>${escapeHtml(o.dekontNo)}</strong>
          </div>
          <div style="font-size:14px; font-weight:700;" class="tabular-nums">
            ${escapeHtml(formatTL(o.amount))} · ${escapeHtml(o.sourceType)} (${o.installment > 1 ? escapeHtml(`${o.installment} Taksit`) : 'Tek Çekim'})
          </div>
          ${
            o.status !== 'IADE_EDILDI'
              ? `
            <div style="margin-top:6px;">
              <button type="button" class="btn-danger-outline" data-refund-order="${escapeHtml(o.orderNo)}">
                İptal / İade Yap
              </button>
            </div>
          `
              : ''
          }
        </div>
      `
        )
        .join('');

      container.querySelectorAll('[data-refund-order]').forEach((b) => {
        b.addEventListener('click', () => requestRefund(b.getAttribute('data-refund-order')));
      });
    }

    openDialog(document.getElementById('ordersModal'));
  }

  function closeOrdersModal() {
    closeDialog(document.getElementById('ordersModal'));
  }

  // =========================================================================
  // TOAST NOTIFICATIONS
  // =========================================================================
  function showToast(msg, isError = false) {
    const c = document.getElementById('toastContainer');
    if (!c) return;
    const toast = document.createElement('div');
    toast.className = isError ? 'toast-msg error' : 'toast-msg';
    toast.setAttribute('role', isError ? 'alert' : 'status');
    toast.textContent = msg;
    c.appendChild(toast);
    window.setTimeout(() => {
      toast.style.opacity = '0';
      toast.style.transition = 'opacity 200ms ease';
      window.setTimeout(() => toast.remove(), 220);
    }, 3600);
  }
})();
