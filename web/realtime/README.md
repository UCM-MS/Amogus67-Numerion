# Numerion realtime

Samostatný Cloudflare Worker posiela polohy medzi hráčmi v akadémii, Divočine, pretekoch a Pulznej aréne. Každá miestnosť má jeden Durable Object v jurisdikcii EÚ. Pri prvom pripojení žiada umiestnenie vo východnej Európe. Zmenené polohy zoskupuje do snímok s cieľovou frekvenciou 60 Hz. Herné príkazy, skóre, zásahy, predmety a uložené profily spracúva bežné HTTP API.

## Nasadenie

Z priečinka `web` a s prístupom do správneho Cloudflare účtu:

```powershell
npx wrangler login
npx wrangler deploy --config realtime/wrangler.jsonc
npx wrangler secret put NUMERION_REALTIME_SECRET --config realtime/wrangler.jsonc
```

Príkaz na nastavenie tajomstva si vypýta náhodný kľúč s aspoň 32 bajtmi. `GET /health` na adrese Workera vráti názov služby, štyri režimy a cieľovú frekvenciu. `NUMERION_ALLOWED_ORIGINS` povoľuje prehliadačovej hre otvoriť socket z verejnej adresy. [Numerion na webe](https://lumen-kroniky-poznania.vezen.chatgpt.site/)

Endpoint `POST /api/unity/rooms/realtime-ticket` na adrese hry vydáva vstupenku v2 prihlásenému členovi miestnosti pre jeho aktuálnu aktivitu. Používa `NUMERION_REALTIME_URL` s WSS adresou služby a rovnaké `NUMERION_REALTIME_SECRET` na hostingu webu. Odpoveď obsahuje úplnú adresu `/v1/rooms/<kód>`. Vstupenka platí 15 sekúnd. Klient ju pošle v správe `hello` a obnovuje približne po 8 sekundách správou `renew`. Pri zmene aktivity otvorí nové pripojenie. Ak relay vypadne, pohyb sa ďalej prenáša cez HTTP.

## Limity bezplatného plánu

Cloudflare Workers Free povoľuje pre SQLite Durable Objects 100 000 účtovaných požiadaviek a 13 000 GB-sekúnd denne. Dvadsať prijatých WebSocket správ sa počíta ako jedna požiadavka. Odoslané WebSocket správy sa do požiadaviek nezapočítavajú. Otvorený socket udržiava miestnosť aktívnu aj bez pohybu. Pri prekročení denného limitu príslušné operácie zlyhajú. Limity sa obnovujú o 00:00 UTC. [Cenník Cloudflare Durable Objects](https://developers.cloudflare.com/durable-objects/platform/pricing/)

## Meranie dvoch hráčov

Spusti z priečinka `web` s Node.js 24 a dostupným Miniflare. Lokálne porovnanie spustí herné HTTP API aj relay. Ak je Miniflare nainštalovaný mimo tohto priečinka, tretí argument je cesta k jeho vstupnému súboru.

```powershell
node scripts/unity-movement-local.mjs 12 all
```

Pri nasadenom HTTP API s aktívnym relayom môžeš zmerať obe cesty cez adresu hry. Test vytvorí samostatné skúšobné miestnosti a po meraní ich opustí.

```powershell
node scripts/unity-movement-latency.mjs https://adresa-hry both 12 all
```

Staršie skripty `realtime/probe.mjs` a `realtime/local-probe-server.mjs` patria k pôvodnému prototypu. Na meranie aktuálneho protokolu v2 použi skripty v priečinku `scripts`.
