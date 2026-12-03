# Zodiak Hair & Shop — .NET 10 Blazor Web App & CMS

Modern, minimalist e-commerce storefront and built-in CMS for **Zodiak Hair & Shop** (Vågengallerian, Nygatan 32, Örebro), styled directly from the monochrome `ZODIAK / HAIR & SHOP` logotype.

## Features
- **Clean "Less Is More" Storefront (Swedish)**: Monochrome editorial aesthetic, responsive product cards, slide-over cart drawer, Click & Collect (Hämta i salong — 0 kr) and shipping checkout.
- **Front-Page Campaigns**: Create, reorder, theme (`Obsidian`, `Sand`, `Alabaster`), and toggle campaigns on the front page directly from `/admin/kampanjer`.
- **Stripe Checkout & Webhooks**: Uses the exact same Stripe configuration keys as `lugosuryoyo/weborders` (`Stripe__SecretKey`, `Stripe__WebhookSecret`, optional `Stripe__ConnectedAccountId`, `Stripe__ApplicationFeeBps`). Webhook endpoint: `POST /api/stripe/webhook`.
- **Built-in CMS (`/admin`)**: Manage Campaigns, Products, Categories, Orders, and Site Content (Hero, Announcement bar, About text, Opening hours, Bokadirekt link, Shipping thresholds).
- **Docker + Contabo CI/CD**: GitHub Actions builds and pushes to `ghcr.io/lugosuryoyo/salongzodiak:latest` and deploys via SSH to `/opt/webserver/sites/salongzodiak.iconcidev.com/deploy.sh` on port `8084`.

## Local Development
```bash
docker compose up --build
```
- Storefront: `http://localhost:8084`
- CMS Admin: `http://localhost:8084/admin` (default: `admin@salongzodiak.se` / `ChangeMe123!`)

## Contabo Server Setup
CI/CD follows the same pattern as `suryoyoplay`: the workflow copies `deploy/docker-compose.prod.yml` and `deploy/deploy.sh` to the server on every deploy and pipes its short-lived `GITHUB_TOKEN` to `deploy.sh`, so the **private** GHCR image is pulled without a permanent `docker login`.

1. Create `/opt/webserver/sites/salongzodiak.iconcidev.com/.env` on Contabo from `deploy/.env.example` (only file you manage by hand).
2. The app joins the shared external Docker network `web`. In Nginx Proxy Manager, forward `salongzodiak.iconcidev.com` to `http://salongzodiak-web:8084` with **Websockets Support** enabled (required for Blazor Server).
4. Configure GitHub repository secrets on `lugosuryoyo/salongzodiak`:
   - `DEPLOY_HOST`
   - `DEPLOY_SSH_KEY`
5. In Stripe Dashboard, point your webhook to `https://salongzodiak.iconcidev.com/api/stripe/webhook` for events:
   - `checkout.session.completed`
   - `checkout.session.expired`
   - `payment_intent.payment_failed`
