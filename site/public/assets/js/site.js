(() => {
  "use strict";

  const doc = document;
  const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)");

  /* Header state */

  const header = doc.querySelector(".site-header");
  const updateHeader = () => {
    if (!header) return;
    header.classList.toggle("is-scrolled", window.scrollY > 8);
  };

  updateHeader();
  window.addEventListener("scroll", updateHeader, { passive: true });

  /* Scroll meter and section-aware navigation */

  const meterFill = doc.getElementById("scroll-meter-fill");
  const navLinks = Array.from(doc.querySelectorAll("#site-nav a[href^='#']")).filter(
    (link) => !link.classList.contains("button")
  );
  const navSections = navLinks
    .map((link) => {
      const href = link.getAttribute("href");
      const section = href && href.length > 1 ? doc.querySelector(href) : null;
      return section ? { link, section } : null;
    })
    .filter(Boolean);

  let scrollFrame = 0;

  const updateScrollUI = () => {
    scrollFrame = 0;
    const max = doc.documentElement.scrollHeight - window.innerHeight;
    const progress = max > 0 ? Math.min(1, Math.max(0, window.scrollY / max)) : 0;
    if (meterFill) meterFill.style.transform = `scaleX(${progress})`;

    const probe = window.scrollY + 150;
    let active = null;

    navSections.forEach((item) => {
      const top = item.section.getBoundingClientRect().top + window.scrollY;
      if (top <= probe) active = item;
    });

    navSections.forEach(({ link }) => {
      const isActive = active && active.link === link;
      link.classList.toggle("is-active", Boolean(isActive));
      if (isActive) link.setAttribute("aria-current", "location");
      else link.removeAttribute("aria-current");
    });
  };

  const requestScrollUI = () => {
    if (!scrollFrame) scrollFrame = window.requestAnimationFrame(updateScrollUI);
  };

  window.addEventListener("scroll", requestScrollUI, { passive: true });
  window.addEventListener("resize", requestScrollUI);
  updateScrollUI();

  /* Reveal on scroll */

  const revealTargets = doc.querySelectorAll("[data-reveal], [data-watch]");

  if (revealTargets.length) {
    if ("IntersectionObserver" in window) {
      const revealObserver = new IntersectionObserver(
        (entries) => {
          entries.forEach((entry) => {
            if (!entry.isIntersecting) return;
            entry.target.classList.add("is-visible");
            revealObserver.unobserve(entry.target);
          });
        },
        { threshold: 0.1, rootMargin: "0px 0px -6% 0px" }
      );

      revealTargets.forEach((item) => revealObserver.observe(item));
    } else {
      revealTargets.forEach((item) => item.classList.add("is-visible"));
    }
  }

  /* Section rail state */

  const pageSections = doc.querySelectorAll("main .section");

  if (pageSections.length && "IntersectionObserver" in window) {
    const sectionObserver = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          entry.target.classList.toggle("is-active", entry.isIntersecting);
        });
      },
      { rootMargin: "-22% 0px -58% 0px", threshold: 0 }
    );

    pageSections.forEach((section) => sectionObserver.observe(section));
  }

  /* Mobile navigation */

  const toggle = doc.getElementById("menu-toggle");
  const nav = doc.getElementById("site-nav");
  const toggleLabel = toggle ? toggle.querySelector(".visually-hidden") : null;

  const closeMenu = () => {
    if (!toggle || !nav) return;
    toggle.setAttribute("aria-expanded", "false");
    nav.classList.remove("is-open");
    doc.body.classList.remove("menu-open");
    if (toggleLabel) toggleLabel.textContent = "Open menu";
  };

  if (toggle && nav) {
    toggle.addEventListener("click", () => {
      const isOpen = toggle.getAttribute("aria-expanded") === "true";
      toggle.setAttribute("aria-expanded", String(!isOpen));
      nav.classList.toggle("is-open", !isOpen);
      doc.body.classList.toggle("menu-open", !isOpen);
      if (toggleLabel) toggleLabel.textContent = isOpen ? "Open menu" : "Close menu";
    });

    nav.querySelectorAll("a").forEach((link) => {
      link.addEventListener("click", closeMenu);
    });

    doc.addEventListener("click", (event) => {
      if (!nav.classList.contains("is-open")) return;
      if (nav.contains(event.target) || toggle.contains(event.target)) return;
      closeMenu();
    });

    doc.addEventListener("keydown", (event) => {
      if (event.key === "Escape" && nav.classList.contains("is-open")) {
        closeMenu();
        toggle.focus();
      }
    });

    const desktopQuery = window.matchMedia("(min-width: 901px)");
    desktopQuery.addEventListener("change", (event) => {
      if (event.matches) closeMenu();
    });
  }

  /* Copy to clipboard */

  const copyStatus = doc.getElementById("copy-status");

  doc.querySelectorAll("[data-copy]").forEach((button) => {
    button.addEventListener("click", async () => {
      const targetId = button.getAttribute("data-copy");
      const target = targetId ? doc.getElementById(targetId) : null;
      if (!target) return;

      const text = (target.innerText || target.textContent || "").trim();
      const original = button.textContent || "Copy";

      try {
        if (navigator.clipboard && window.isSecureContext) {
          await navigator.clipboard.writeText(text);
        } else {
          const range = doc.createRange();
          range.selectNodeContents(target);
          const selection = window.getSelection();
          if (selection) {
            selection.removeAllRanges();
            selection.addRange(range);
          }
          doc.execCommand("copy");
          if (selection) selection.removeAllRanges();
        }

        button.textContent = "Copied";
        button.classList.add("is-copied");
        if (copyStatus) copyStatus.textContent = "Copied to clipboard";

        window.setTimeout(() => {
          button.textContent = original;
          button.classList.remove("is-copied");
        }, 1800);
      } catch (error) {
        if (copyStatus) copyStatus.textContent = "Copy failed";
      }
    });
  });

  /* Inline sequence preview */

  const preview = doc.getElementById("preview");
  const video = doc.getElementById("preview-video");
  const audio = doc.getElementById("preview-audio");
  const playButton = doc.getElementById("play-sequence");
  const playLabel = doc.getElementById("play-label");
  const tape = doc.getElementById("preview-tape");
  const progress = doc.getElementById("preview-progress");
  const status = doc.getElementById("preview-status");
  const keycaps = Array.from(doc.querySelectorAll("[data-keycap]"));
  const fullscreenButton = doc.getElementById("fullscreen-button");
  const monitorCue = doc.getElementById("monitor-cue");
  const monitorCueLabel = doc.getElementById("monitor-cue-label");

  const SEQUENCE_END = 8.5;
  const KILL_AT = 7.6;

  let state = "idle";
  let completeTimer = 0;
  let keyTimer = 0;

  const setProgress = (value) => {
    const time = Math.max(0, Math.min(SEQUENCE_END, value));
    if (progress) progress.style.width = `${(time / SEQUENCE_END) * 100}%`;
    if (tape) tape.setAttribute("aria-valuenow", time.toFixed(1));
  };

  const setPlayState = (nextState) => {
    if (playLabel) {
      if (nextState === "playing") playLabel.textContent = "Stop preview";
      else if (nextState === "complete") playLabel.textContent = "Replay";
      else playLabel.textContent = "Play preview";
    }

    if (monitorCueLabel) {
      if (nextState === "playing") monitorCueLabel.textContent = "Stop";
      else if (nextState === "complete") monitorCueLabel.textContent = "Replay";
      else monitorCueLabel.textContent = "Play";
    }

    if (playButton) {
      if (nextState === "playing") playButton.setAttribute("aria-label", "Stop the sequence preview");
      else if (nextState === "complete") playButton.setAttribute("aria-label", "Replay the sequence preview with sound");
      else playButton.setAttribute("aria-label", "Play the sequence preview with sound");
    }
  };

  const announce = (text) => {
    if (status) status.textContent = text;
  };

  const startAmbient = () => {
    if (!video || state !== "idle" || doc.hidden || reduceMotion.matches) return;
    if (doc.body.classList.contains("takeover-open")) return;
    video.loop = true;
    video.muted = true;
    video.play().catch(() => {});
  };

  const stopSequence = (quiet = false) => {
    window.clearTimeout(completeTimer);
    window.clearTimeout(keyTimer);
    state = "idle";
    setPlayState("idle");

    if (audio) {
      audio.pause();
      audio.currentTime = 0;
    }

    if (video) {
      video.pause();
      video.loop = true;
      video.muted = true;
      video.currentTime = 0;
    }

    if (preview) preview.classList.remove("is-playing", "is-complete", "is-killing");
    setProgress(0);
    if (!quiet) announce("Preview stopped.");
    startAmbient();
  };

  const flashKeys = () => {
    keycaps.forEach((key, index) => {
      window.setTimeout(() => key.classList.add("is-pressed"), index * 70);
    });

    keyTimer = window.setTimeout(() => {
      keycaps.forEach((key) => key.classList.remove("is-pressed"));
    }, 300);
  };

  const finishSequence = () => {
    if (state !== "playing") return;

    state = "complete";
    if (preview) {
      preview.classList.remove("is-playing");
      preview.classList.add("is-complete", "is-killing");
      window.setTimeout(() => preview.classList.remove("is-killing"), 320);
    }

    setProgress(KILL_AT);
    setPlayState("complete");
    announce("Preview complete. AnyDesk is killed when the sound ends.");

    window.clearTimeout(completeTimer);
    completeTimer = window.setTimeout(() => {
      if (state !== "complete") return;
      if (video && !video.paused) video.pause();
      setProgress(SEQUENCE_END);
    }, 900);
  };

  const playSequence = async () => {
    if (!audio || !video) return;

    if (state === "playing") {
      stopSequence();
      return;
    }

    if (state === "complete") stopSequence(true);

    window.clearTimeout(completeTimer);
    if (preview) preview.classList.remove("is-complete", "is-killing");

    audio.pause();
    audio.currentTime = 0;
    video.pause();
    video.currentTime = 0;
    video.loop = false;
    video.muted = true;

    state = "playing";
    if (preview) preview.classList.add("is-playing");
    setProgress(0);
    setPlayState("playing");
    flashKeys();

    try {
      await audio.play();
      video.play().catch(() => {});
      announce("Playing the default sequence.");
    } catch (error) {
      stopSequence(true);
      setPlayState("idle");
      announce("The preview could not start. Press the keys to try again.");
    }
  };

  if (playButton) playButton.addEventListener("click", playSequence);

  if (audio) {
    audio.addEventListener("timeupdate", () => {
      if (state === "playing") setProgress(audio.currentTime);
    });
    audio.addEventListener("ended", finishSequence);
    audio.addEventListener("error", () => {
      if (state !== "playing") return;
      state = "idle";
      if (preview) preview.classList.remove("is-playing");
      setPlayState("idle");
      announce("The preview sound could not be loaded.");
      startAmbient();
    });
  }

  if (video) {
    video.addEventListener("ended", () => {
      if (state === "idle") startAmbient();
    });
    video.addEventListener("error", () => {
      if (preview) preview.classList.add("has-error");
      setPlayState("idle");
      announce("The preview video could not be loaded.");
    });
  }

  if (preview && playButton) {
    preview.addEventListener("click", (event) => {
      if (event.target.closest("button")) return;
      playSequence();
    });
    preview.style.cursor = "pointer";
  }

  startAmbient();

  /* A quiet teaser: the keys press once after the hero settles. */

  if (playButton && !reduceMotion.matches) {
    window.setTimeout(() => {
      if (state === "idle" && !doc.hidden) flashKeys();
    }, 1700);
  }

  /* Follow-cursor cue on the monitor. */

  if (monitorCue && preview && window.matchMedia("(hover: hover) and (pointer: fine)").matches) {
    const screen = preview.querySelector(".monitor-screen");

    if (screen) {
      screen.addEventListener("pointerenter", () => {
        monitorCue.classList.add("is-visible");
      });
      screen.addEventListener("pointerleave", () => {
        monitorCue.classList.remove("is-visible");
      });
      screen.addEventListener("pointermove", (event) => {
        const rect = screen.getBoundingClientRect();
        const x = Math.max(30, Math.min(rect.width - 30, event.clientX - rect.left));
        const y = Math.max(20, Math.min(rect.height - 20, event.clientY - rect.top));
        monitorCue.style.left = `${x}px`;
        monitorCue.style.top = `${y}px`;
      });
    }
  }

  /* Fullscreen takeover */

  const takeover = doc.getElementById("takeover");
  const takeoverVideo = doc.getElementById("takeover-video");
  const takeoverAudio = doc.getElementById("takeover-audio");
  const takeoverEnd = doc.getElementById("takeover-end");
  const takeoverHint = doc.getElementById("takeover-hint");
  const takeoverFlash = doc.getElementById("takeover-flash");
  const takeoverExit = doc.getElementById("takeover-exit");
  const takeoverReplay = doc.getElementById("takeover-replay");
  const takeoverClose = doc.getElementById("takeover-close");
  const pageRegions = [doc.querySelector(".site-header"), doc.getElementById("main"), doc.querySelector(".site-footer")].filter(Boolean);

  let takeoverOpen = false;
  let takeoverState = "idle";
  let takeoverTimer = 0;
  let takeoverFlashTimer = 0;
  let hintTimer = 0;
  let lastFocus = null;

  const setTakeoverHint = () => {
    if (!takeoverHint) return;
    takeoverHint.classList.remove("is-dim");
    window.clearTimeout(hintTimer);
    hintTimer = window.setTimeout(() => {
      if (takeoverOpen) takeoverHint.classList.add("is-dim");
    }, 2600);
  };

  const takeoverFocusable = () => {
    if (!takeover) return [];
    return Array.from(takeover.querySelectorAll("button, [href]")).filter(
      (element) => !element.disabled && element.offsetParent !== null
    );
  };

  const startTakeoverPlayback = async () => {
    if (!takeoverAudio || !takeoverVideo) return;

    window.clearTimeout(takeoverTimer);
    window.clearTimeout(takeoverFlashTimer);
    takeoverState = "playing";
    if (takeoverEnd) takeoverEnd.hidden = true;
    if (takeoverFlash) takeoverFlash.classList.remove("is-flashing");
    takeover.classList.remove("is-killing");

    takeoverAudio.pause();
    takeoverAudio.currentTime = 0;
    takeoverVideo.pause();
    takeoverVideo.currentTime = 0;
    takeoverVideo.muted = true;
    takeoverVideo.loop = false;

    try {
      await takeoverAudio.play();
      takeoverVideo.play().catch(() => {});
      takeoverTimer = window.setTimeout(() => {
        if (takeoverOpen && takeoverState === "playing") finishTakeover();
      }, 10000);
      if (takeoverFlash) {
        takeoverFlashTimer = window.setTimeout(() => {
          if (!takeoverOpen || takeoverState !== "playing" || reduceMotion.matches) return;
          takeoverFlash.classList.add("is-flashing");
          takeover.classList.add("is-killing");
          window.setTimeout(() => takeover.classList.remove("is-killing"), 420);
        }, 7480);
      }
    } catch (error) {
      takeoverVideo.play().catch(() => {});
      takeoverTimer = window.setTimeout(() => {
        if (takeoverOpen && takeoverState === "playing") finishTakeover();
      }, 10000);
    }
  };

  const finishTakeover = () => {
    if (takeoverState !== "playing") return;

    takeoverState = "complete";
    window.clearTimeout(takeoverTimer);

    takeoverTimer = window.setTimeout(() => {
      if (!takeoverOpen) return;
      if (takeoverVideo) takeoverVideo.pause();
      if (takeoverEnd) {
        takeoverEnd.hidden = false;
        if (takeoverReplay) takeoverReplay.focus();
      }
      if (takeoverHint) takeoverHint.classList.add("is-dim");
    }, 900);
  };

  const openTakeover = () => {
    if (!takeover || takeoverOpen) return;

    takeoverOpen = true;
    lastFocus = doc.activeElement;
    if (!lastFocus || lastFocus === doc.body) lastFocus = fullscreenButton;
    stopSequence(true);
    if (video) video.pause();

    takeover.hidden = false;
    doc.body.classList.add("takeover-open");
    pageRegions.forEach((region) => {
      region.inert = true;
    });

    setTakeoverHint();
    startTakeoverPlayback();

    if (takeoverExit) takeoverExit.focus();

    if (takeover.requestFullscreen && doc.fullscreenElement !== takeover) {
      takeover.requestFullscreen().catch(() => {});
    }
  };

  const closeTakeover = () => {
    if (!takeover || !takeoverOpen) return;

    takeoverOpen = false;
    takeoverState = "idle";
    window.clearTimeout(takeoverTimer);
    window.clearTimeout(takeoverFlashTimer);
    window.clearTimeout(hintTimer);
    if (takeoverFlash) takeoverFlash.classList.remove("is-flashing");
    takeover.classList.remove("is-killing");

    if (takeoverAudio) {
      takeoverAudio.pause();
      takeoverAudio.currentTime = 0;
    }
    if (takeoverVideo) {
      takeoverVideo.pause();
      takeoverVideo.currentTime = 0;
    }

    takeover.hidden = true;
    if (takeoverEnd) takeoverEnd.hidden = true;
    doc.body.classList.remove("takeover-open");
    pageRegions.forEach((region) => {
      region.inert = false;
    });

    if (doc.fullscreenElement) {
      doc.exitFullscreen().catch(() => {});
    }

    if (lastFocus && typeof lastFocus.focus === "function") lastFocus.focus();
    lastFocus = null;
    startAmbient();
  };

  if (fullscreenButton) fullscreenButton.addEventListener("click", openTakeover);

  if (takeoverExit) takeoverExit.addEventListener("click", closeTakeover);
  if (takeoverClose) takeoverClose.addEventListener("click", closeTakeover);
  if (takeoverReplay) {
    takeoverReplay.addEventListener("click", () => {
      startTakeoverPlayback();
      setTakeoverHint();
      if (takeoverExit) takeoverExit.focus();
    });
  }

  if (takeoverAudio) {
    takeoverAudio.addEventListener("ended", finishTakeover);
    takeoverAudio.addEventListener("error", () => {
      if (takeoverOpen && takeoverState === "playing") {
        window.clearTimeout(takeoverTimer);
        takeoverTimer = window.setTimeout(finishTakeover, 700);
      }
    });
  }

  if (takeover) {
    takeover.addEventListener("keydown", (event) => {
      if (event.key !== "Tab") return;
      const items = takeoverFocusable();
      if (!items.length) return;
      const first = items[0];
      const last = items[items.length - 1];

      if (event.shiftKey && doc.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && doc.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    });
  }

  doc.addEventListener("keydown", (event) => {
    if (event.key === "Escape" && takeoverOpen) {
      event.preventDefault();
      closeTakeover();
      return;
    }

    /* The real hotkey, simulated on the page. */
    if (
      (event.ctrlKey || event.metaKey) &&
      event.altKey &&
      (event.code === "KeyK" || (event.key || "").toLowerCase() === "k") &&
      !event.repeat
    ) {
      event.preventDefault();
      openTakeover();
    }
  });

  doc.addEventListener("fullscreenchange", () => {
    if (!doc.fullscreenElement && takeoverOpen) closeTakeover();
  });

  /* Pointer-responsive details, desktop only */

  const finePointer = window.matchMedia("(hover: hover) and (pointer: fine)");
  const heroDevice = doc.querySelector(".hero-device");

  if (heroDevice && preview && finePointer.matches && !reduceMotion.matches) {
    let tiltFrame = 0;
    const screen = preview.querySelector(".monitor-screen");

    heroDevice.addEventListener("pointermove", (event) => {
      const rect = heroDevice.getBoundingClientRect();
      const px = (event.clientX - rect.left) / rect.width;
      const py = (event.clientY - rect.top) / rect.height;

      if (tiltFrame) window.cancelAnimationFrame(tiltFrame);
      tiltFrame = window.requestAnimationFrame(() => {
        const rotateY = ((px - 0.5) * 2.6).toFixed(2);
        const rotateX = ((0.5 - py) * 2.0).toFixed(2);
        preview.style.transform = `perspective(1200px) rotateX(${rotateX}deg) rotateY(${rotateY}deg)`;
        preview.classList.add("is-tilting");
        if (screen) {
          screen.style.setProperty("--gx", `${(px * 100).toFixed(1)}%`);
          screen.style.setProperty("--gy", `${(py * 100).toFixed(1)}%`);
        }
      });
    });

    heroDevice.addEventListener("pointerleave", () => {
      if (tiltFrame) window.cancelAnimationFrame(tiltFrame);
      preview.classList.remove("is-tilting");
      preview.style.transform = "";
    });
  }

  doc.querySelectorAll("[data-magnetic]").forEach((element) => {
    if (!finePointer.matches || reduceMotion.matches) return;

    element.classList.add("is-magnetic");
    let magnetFrame = 0;

    element.addEventListener("pointermove", (event) => {
      const rect = element.getBoundingClientRect();
      const x = ((event.clientX - rect.left) / rect.width - 0.5) * 8;
      const y = ((event.clientY - rect.top) / rect.height - 0.5) * 10;

      if (magnetFrame) window.cancelAnimationFrame(magnetFrame);
      magnetFrame = window.requestAnimationFrame(() => {
        element.style.setProperty("--mag-x", `${x.toFixed(1)}px`);
        element.style.setProperty("--mag-y", `${y.toFixed(1)}px`);
      });
    });

    element.addEventListener("pointerleave", () => {
      if (magnetFrame) window.cancelAnimationFrame(magnetFrame);
      element.style.setProperty("--mag-x", "0px");
      element.style.setProperty("--mag-y", "0px");
    });
  });

  const downloadSection = doc.getElementById("download");

  if (downloadSection && finePointer.matches && !reduceMotion.matches) {
    let spotFrame = 0;

    downloadSection.addEventListener("pointermove", (event) => {
      const rect = downloadSection.getBoundingClientRect();
      const x = ((event.clientX - rect.left) / rect.width) * 100;
      const y = ((event.clientY - rect.top) / rect.height) * 100;

      if (spotFrame) window.cancelAnimationFrame(spotFrame);
      spotFrame = window.requestAnimationFrame(() => {
        downloadSection.style.setProperty("--spot-x", `${x.toFixed(1)}%`);
        downloadSection.style.setProperty("--spot-y", `${y.toFixed(1)}%`);
        downloadSection.classList.add("has-spotlight");
      });
    });

    downloadSection.addEventListener("pointerleave", () => {
      if (spotFrame) window.cancelAnimationFrame(spotFrame);
      downloadSection.classList.remove("has-spotlight");
    });
  }

  /* Pause the ambient preview when it leaves the viewport */

  if (preview && video && "IntersectionObserver" in window) {
    const ambientObserver = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (entry.isIntersecting) {
            if (state === "idle") startAmbient();
          } else if (state === "idle") {
            video.pause();
          }
        });
      },
      { threshold: 0.08 }
    );

    ambientObserver.observe(preview);
  }

  /* Pause media when the page is out of view */

  doc.addEventListener("visibilitychange", () => {
    if (doc.hidden) {
      if (state === "playing") stopSequence(true);
      if (takeoverOpen) closeTakeover();
      if (video) video.pause();
      if (takeoverVideo) takeoverVideo.pause();
    } else {
      startAmbient();
    }
  });

  window.addEventListener("pagehide", () => {
    if (audio) audio.pause();
    if (video) video.pause();
    if (takeoverAudio) takeoverAudio.pause();
    if (takeoverVideo) takeoverVideo.pause();
  });

  reduceMotion.addEventListener("change", (event) => {
    if (event.matches) {
      if (video) video.pause();
    } else if (state === "idle") {
      startAmbient();
    }
  });
})();
