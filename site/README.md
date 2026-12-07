# KillAny site

Static marketing site for [KillAny](https://github.com/crabbycrabb1111/anykill), the silent AnyDesk kill switch for Windows.

Live at **https://anykill-site.netlify.app/**

No framework, no build step. The whole site is plain HTML, CSS, and JavaScript in `public/`.

## Preview locally

From the repository root:

```powershell
python -m http.server 4173 --directory site/public
```

Open http://127.0.0.1:4173/.

## Deploy to Netlify

The root `netlify.toml` sets the publish directory to `site/public`. There is nothing to build.

### Git integration

1. In Netlify: **Add new site → Import an existing project → GitHub**.
2. Select `crabbycrabb1111/anykill`.
3. Base directory: leave empty.
4. Build command: leave empty.
5. Publish directory: `site/public` (already set by `netlify.toml`).
6. Deploy.

Netlify reads `public/_headers` from the publish directory. It contains the security headers and caching rules.

### Drag and drop

Go to https://app.netlify.com/drop and drag the **`site/public`** folder into the drop zone. `index.html` must be at the top level of the uploaded folder.

### CLI

```powershell
npx netlify-cli login
npx netlify-cli deploy --prod --dir=site/public
```

## If the deploy fails

- **Build failed:** Netlify is trying to run a build command. Clear it in **Site configuration → Build & deploy → Build settings**. This site needs no command.
- **Repository not found:** grant the Netlify GitHub app access to the repository in GitHub **Settings → Applications → Netlify**.
- **Deploy works but the site is 404:** the wrong folder was uploaded. Upload `site/public`, not the repository root.

## URLs

The live site URL `https://anykill-site.netlify.app/` is used in:

- `public/index.html` (`canonical`, `og:url`, `og:image`, `twitter:image`)
- `public/robots.txt`
- `public/sitemap.xml`

If the site gets a custom domain, replace those URLs first.

## Structure

```
site/
  public/
    index.html
    404.html
    robots.txt
    sitemap.xml
    _headers
    assets/
      css/site.css
      js/init.js
      js/site.js
      fonts/archivo-var.woff2
      fonts/OFL-Archivo.txt
      media/sequence.mp4
      media/sequence-sfx.mp3
      media/poster.jpg
      img/
```

## Media and licensing

- The sequence video and SFX are the original KillAny stock assets, generated for the project. They are MIT licensed with the project.
- Archivo is licensed under the SIL Open Font License 1.1. The license text is in `public/assets/fonts/OFL-Archivo.txt`.
- The site code is MIT licensed. See the repository `LICENSE`.

## Notes

- The hero monitor autoplays muted. Press the keycaps or the monitor to run the real 7.6 s SFX and pause the video at the kill point.
- The actual product hotkey, Ctrl + Alt + K, opens the fullscreen simulation from anywhere on the page.
- Reduced-motion preferences disable autoplay, the keycap teaser, entrance animations, and the takeover flash.
