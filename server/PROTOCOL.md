# What the app and the server say to each other

Step 1 of docs/THIET-KE-TAI-KHOAN.md: accounts, the bag of fish, clothes, presents. Friends, letters, guilds and the giant fish still go
through Firebase. The rule behind all of it: **the app asks, the server decides.** The app may say "I am at work", never "I have this".

## Pieces

- `server/src/index.js`: the Worker. HTTP only: pages, sign in at Google, hands `/play` over to the room. Keeps nothing.
- `server/src/room.js`: the Durable Object `Room`, one for everybody (`idFromName("all")`, location hint `apac-se`). WebSocket hibernation API.
  Glue only: sockets, timers, SQLite. No rule of the game in here.
- `server/src/game.js`: class `Game`, all rules, knows nothing of Cloudflare. `new Game({ db, now, dice, say, send, drop, check, keys })`
  - `db`: `{ all(sql, ...args) -> rows, run(sql, ...args), tx(fn), rows }`, `rows` counts what was written, over `ctx.storage.sql` in the room, over `node:sqlite` in tests
  - `now()`: milliseconds. `dice()`: [0, 1), from crypto. `say(line, message)`: to one socket. `send(account, message, but)`: to every open socket
    of that account except `but`. `drop(account, code, which)`: closes those of them for which `which(line)` is true. `check(token)`: see The old identity
  - `keys`: settings that tests change (`oldUntil`, `day` limits...)
- `server/src/google.js`: what is asked of Google: the code of a sign-in, the token of an old identity. `server/src/pages.js`: the text of the two pages.
- `server/src/rules.json`: species, clothes, prices, giants. Written from the C# source by the test program and checked by it, never by hand.
- `server/test/*.test.js`: `node --test`, over `node:sqlite`. `server/local.js`: the same `index.js` and `room.js` behind a plain node http + WebSocket server with
  a stand-in for Google (`GET /login?...&who=b` is the test person "b"), so the app can be tried without Cloudflare. No packages needed for either of them.

Settings of the Worker: `GOOGLE_ID`, `GOOGLE_SECRET` (secret), `ADMIN_KEY` (secret), `OLD_UNTIL` (milliseconds), `FIREBASE_PROJECT`.
Nothing secret is in the repository. `GOOGLE_AUTH`, `GOOGLE_TOKEN` and `FIREBASE_KEYS` put other addresses in place of Google's, for tries on one computer. Never set them on the real one.

## Signing in

1. The app opens a listener on 127.0.0.1 with a free port, makes `state` (32 random bytes, base64url), `verifier` (PKCE, 43+ characters).
   It opens the browser at `GET <site>/login?port=<port>&state=<state>&challenge=<base64url(sha256(verifier))>`.
2. The Worker checks the three (port 1024..65535, 43..128 characters of `[A-Za-z0-9_-]`) and answers 302 to Google: `response_type=code`,
   `scope=openid`, `code_challenge_method=S256`, `prompt=select_account`, `redirect_uri=http://127.0.0.1:<port>/`.
3. Google sends the browser to the listener with `code` and `state`. A wrong `state` is ignored. The page it gets says in Vietnamese that the app can be used now.
4. The app: `POST <site>/login` `{ code, verifier, port }`. The Worker swaps the code at Google (with the secret), checks `iss`, `aud`, `exp` of the
   id_token it gets straight from Google, and gives `sub` to the room. Answer `200 { session, fresh }`: `session` is 32 random bytes in
   base64url, `fresh` is true when the account was made just now. Errors: `400`/`401`/`403 { why }` with `why` one of `code` (400), `google` (401), `banned`, `busy` (403).
   `busy`: more than 30 tries a minute from one address (of IPv6 the first four groups, one connection owns all the rest), more than 20 sign-ins
   a day of one person, or the server cannot write just now.
5. The room keeps only sha-256 of the session. It ends after 60 days without use. At most 10 sessions per account, the oldest goes.

Only `openid` is asked for, so no address, name or picture ever gets here. The app keeps the session with DPAPI (`account.key`).

## The line

`GET <site>/play?v=1` as a WebSocket with `Authorization: Bearer <session>`. All messages are JSON text with a type `t`, at most 16 KB.
The app sends the text `p` every 30 seconds, `setWebSocketAutoResponse` answers `q`. Nothing for 75 seconds: the line is dead, connect again
after 2, 4, 8 ... 60 seconds, each time times 0.7 to 1.3.

Refused before the upgrade with a plain status and an empty body: `401` no such session, `403` banned, `426` version too old. The empty body matters: the proxy of an
office says 401 or 403 too, but with a page, and that must not sign anybody out. Closed later with `4001` signed out or
deleted, `4003` banned, `4008` too many messages, `4009` too many sockets (5 per account, the oldest goes), `1009` a message over 16 KB.
More than 40 messages at once or 4 a second in the long run is too many. All sockets of an account count together, the one that sent the last one is closed.
Ten ids in `seen` count like one more message.

The first message is always `me`. Everything the app needs is in there, so every reconnect starts from the truth.
When a fish is on the hook already, `bite` comes right after it. `bag`, `cast`, `bite` and `notice` go to all computers of the account, `wait`, `full`, `ok` and `no`
only to the one that asked, `keep` to the others. A `bite` or `land` with an `id` that is not in the water (any more) gets the `cast` or `bite` that is.

### From the server

| `t` | |
|---|---|
| `me` | `{ id, now, name, old, sessions, linked, bag, cast, keep: { herd: {rev, text}, friends: {rev, text} }, notices: [...] }`. `linked`: the Firebase uid or null. A `keep` that was never sent is missing. The oldest 100 `notices`, the rest next time |
| `bag` | the whole bag: `{ fish: { "<name>": [caught, best kg, stock] }, own: ["Straw", ...], dried, today, left }`. `left`: how many can still be caught today |
| `cast` | the line is in the water: `{ id, need, ago }`, both in seconds. `need`: work it takes until a bite, `ago`: how long it has been in (below 0: not yet) |
| `bite` | `{ id, fish, kg, heavy, ago }` |
| `wait` | `{ id, s }`: asked too early, ask again in `s` seconds. Also (60) when a rare fish could not be written |
| `full` | `{ id, s }`: enough for today, the next day begins in `s` seconds (midnight in Vietnam) |
| `notice` | `{ id, what: "fish"\|"skin", from, name, fish, n, skin, had, at }` a present that has come. `from`: the Firebase uid of the giver. It is in the bag already |
| `ok` / `no` | answer to a request with `n`: `{ n }` / `{ n, why }`. `ok` has `rev` for `keep` (the new one) and `old` for `link`. What it changed in the bag comes before it |
| `keep` | another computer of the same account changed it: `{ what, rev, text }` |
| `here` | another computer of the same account is the one in use |
| `sessions` | `{ n }`: so many computers are signed in now. To all open ones, when somebody signs in or out |

### From the app

Those with `n` (a number that goes up) get `ok` or `no`.

| `t` | |
|---|---|
| `bite` | `{ id, calm, king }`: the line of cast `id` is full. `calm` 0..1, `king` boolean |
| `land` | `{ id }`: it is pulled out |
| `buy` | `{ n, skin }` |
| `pay` | `{ n, what: "guild" }` |
| `give` | `{ n, key, to, fish, count }` or `{ n, key, to, skin }`. `to`: a Firebase uid, `key`: 16+ characters made once per present |
| `giant` | `{ n, round }`: I was drawn for this one |
| `link` | `{ n, token, own }`: a Firebase ID token of the identity this computer has, and the clothes from before there were accounts |
| `name` | `{ name }`, at most 16 characters |
| `keep` | `{ n, what: "herd"\|"friends", rev, text }`, at most 8 KB. `rev`: the one it was made from. Another one is there by now: `no` `old`, and `keep` with the newer one |
| `seen` | `{ ids: [...] }` notices that were shown, 100 at most |
| `here` | somebody works at this computer: goes on to the others of the account. The app says it once a minute at most, and only when there are others |
| `out` | `{ n }` signs out all other computers. `{ n, me: true }` this one |
| `erase` | `{ n }` deletes the account and everything about it |

`why`: `poor` (not enough fish), `had` (owned already; `link`: this account has another identity), `unknown` (a field is wrong, or no such thing; `giant`: no start), `nobody` (no account behind that uid), `self`, `young`, `limit`, `early`, `twice`,
`taken` (that identity belongs to another account), `token`, `old` (`keep`: see there; `giant`: too long ago), `big`,
`busy` (nothing has changed, the same again in a minute).

Unknown types and malformed messages (no JSON, no good `n`, for `bite`, `land`, `name`, `seen` any wrong field) are ignored, and count for the limit of messages.

## Rules

**Fishing.** As in `src/Fishing/Angler.cs`: `need` = 32 + 40·dice seconds. The chances, the weight, `heavy` = 6 + 5·rank + 6·dice are the same.
- `bite` counts when `now >= castAt + need - 2 s`. Else `wait`. The same cast twice gives the same fish: it is drawn once.
- `calm` is believed only as far as there was time for it: while nobody works the line goes at .45, so `calm <= ((elapsed - need) / .55 - 16) / 60`.
- `king` (chances · 1.5) is believed when this account got a giant in the last 72 hours.
- `land` counts at `biteAt + max(2.5, heavy / 1.7) - 2 s`, else `wait`. Then the fish is in the bag, everybody of the account gets `bag` and the next `cast`.
  It starts after the fish has been shown: 5.5 s, from rare up 9 s.
- An account has one line, however many computers. 500 a day, the day is that of Vietnam (UTC+7). Dried fish as `Species.Worth`.

**Clothes.** `buy`: the price goes, the clothes come, in one transaction. Never twice. `pay guild`: 30 Cá rô, 10 Cá hồng, 1 Cá deadline.

**Presents.** Taken and given in one transaction, with the notice. The same `key` from the same account again is `ok` and changes nothing.
1..99 of one kind, never a giant. 200 fish and 5 clothes a day. Accounts younger than 3 days give nothing, unless `old`. Clothes are paid with the fish they cost, who gives them
does not need to have them. Clothes the other one has already become the fish they cost, as in `Angler.UnpackClothes`.
Until the friends are on the server (step 2) it does not know who is a friend of whom: everybody who has somebody's uid can give. The present is in the bag then,
but the app shows only those of friends, else strangers could write on the screen.

**Giants.** The server works out the start, fish, weight and share of a round from the same numbers as `Giant.cs` (64-bit, BigInt).
`round` has to be a start, 5..240 s ago, once per account, at most 64 a day. The fish goes in the book (and counts as one there is, as in `Angler.Haul`), the share only in the stock. Step 2 closes
what is left open here: who was drawn is still said by the app.

**The old identity.** `link` checks the token: RS256 with Google's keys (`https://www.googleapis.com/service_accounts/v1/jwk/securetoken@system.gserviceaccount.com`,
kept as long as Cache-Control says), `aud` = project, `iss` = `https://securetoken.google.com/<project>`, `exp`, `sub`. The check is done outside the Game
and handed in as `{ uid, since }`, `since` = `auth_time`. One uid belongs to one account for good and an account has one uid.
`old` is set when `since < OLD_UNTIL`, once per uid. Only then the clothes in `own` are taken over. sha-256 of such a uid stays after `erase`:
else erasing and linking again would give the clothes, and the right to give, over and over. Fish are never taken over: everybody starts at 0.

**Keeping.** `account`, `session`, `notice`, `ledger` and anything about clothes, presents, giants, rare fish and `keep` is written at once.
Common fish and casts only change the bag in memory, and it is written at the latest 10 minutes later, 50 bags at a time (one that changes again meanwhile waits for the next round), or after 20 seconds in which nobody
asked for anything. A pending write keeps the room awake, after it the room may sleep. A new version waits five minutes for that and then takes over anyway, with
many people that is always so: `save` first, then deploy with `--durable-objects-code-update-mode immediate`, else the fish that are not written are gone.
`name` and `keep` together change 300 times a day at most, then `limit`. That and the 20 sign-ins are counted for the person of Google, in memory:
`erase` does not start them over. One bag is one row (`bag.json`).

**Ledger.** A row for each rare or better fish, purchase, present (both sides), giant, takeover, sign in, ban. 90 days.

**Admin.** `POST /admin` with `Authorization: Bearer <ADMIN_KEY>`, `{ do: "stats" }`, `{ do: "find", text }`, `{ do: "look"|"ban"|"unban", id }` -> `{ sockets, answer }`. `server/admin.js` calls it.
`{ do: "save" }` writes all bags at once, before a new version.
`stats`: open sockets, accounts, rows written and messages since midnight UTC, so the free limits can be watched.
`{ do: "back", at }` (milliseconds, at most 30 days ago) puts the whole database back to that moment: `ctx.storage.getBookmarkForTime`,
`onNextSessionRestoreBookmark`, `ctx.abort()`. In `room.js`, the Game knows nothing of it. Bags that wait for their write are dropped, not written.
Cats, friends and sessions go back with it: who signed in for the first time after that moment has to do so again. Cloudflare has
no button for this, so without it there is no way back. Answers with the bookmark from just before, `{ do: "back", bookmark }` undoes it.

## The app

`src/Account/Line.cs`: threads, WebSocket (System.Net.WebSockets.ClientWebSocket), browser sign-in. `src/Account/Account.cs`: what the rest of the app sees,
all of it on the UI thread:

```csharp
static class Account
{
    public static string Site;                    // "" until there is a server: then the app is as it was before
    public static bool Ready, SignedIn, Up;       // has a server; has a session; the line is up and "me" has come
    public static bool Open;                      // may fish, dress and have friends: no server yet, or signed in
    public static bool Busy; public static string Problem; // signing in; what to tell the user, or null
    public static int Sessions; public static string Id;
    public static bool Trying;                    // the line is up or will be. If not, Problem says why (banned, version too old)
    public static int Left;                       // fish that can still be caught today
    public static Action Changed;                 // for the pages
    public static void Load(); public static void Stop();
    public static void SignIn(); public static void CancelSignIn(); public static void SignOut(); public static void SignOutOthers(Action<string> done); public static void Erase(Action<string> done);
    public static void Buy(Outfit o, Action<string> done);            // done(null) or done(what went wrong, in Vietnamese)
    public static void PayGuild(Action<string> done);
    public static void Give(string uid, Species fish, int n, Action<string> done);
    public static void Give(string uid, Wardrobe suit, Action<string> done);
    public static void Giant(long round);          // tried again until answered
    public static void KeepHerd(); public static void KeepFriends(); // it has changed, sent within ten seconds
    public static void Befriend();                 // the user has gone online: time to have an identity
}
```

- `Angler` keeps its local mode (tests, ponds of friends). With `Judge` set it asks instead of drawing: at a full line `Judge.Bite(calm)`, when it is pulled out
  `Judge.Land()`, and waits for `Hook(fish, kg, heavy)` and `Cast(need, ago)`. Without a line nothing bites, the cat just sits there.
- An unsent present or giant waits in `chua-gui.txt`, with the account it is from. A request that was under way when the line broke is given up with a reason,
  only presents and giants are asked again.
- `keep` `herd` is `cat<tab><name of the cat that stands for me>` and then `herd.txt`. `keep` `friends` is what `friends.key` holds: uid, refresh token, code, friends.
- `fish.txt` only keeps how the pond stands (`on`, `at`, `left`, `crown`). The old one is copied once to `fish-truoc-tai-khoan.txt`.
- Not signed in: cats run about, no fishing, no closet, no friends. The pages say why and have the button.
- After the first `me`: not `linked` → `link` with the identity of this computer; `taken` → a new identity, then `link`. `linked` to another uid than the one here →
  take `keep.friends` over. The herd: the one of the server wins over the one here, except when the server has none, or when the one here was made from that very `rev`
  and changed after it. The herd from before the first sign-in is copied to `herd-truoc-tai-khoan.txt`. A computer that was never online makes no identity, and links none, until the user goes online.
- `account.key`: session, `rev` of the herd, was it changed after that, sha-256 of what was sent last (the answer may not have come before the app was closed), were the friends changed.
- Several computers with one account: only the one that was used last shows its cat to the friends and says goodbye. That one takes the letters off Firebase as well, but not
  when nobody has touched it for five minutes: they wait for whichever computer is used next.
- A fish this version does not know comes out as some junk, and the cat says that there is an update. The bag of the server has the real one.
- Letters of kind `fish` with a text from older versions put nothing into the bag any more, a note says that the giver has to update.
- Signing out takes the friends' identity off this computer too. When the server may not have it yet it stays in `friends-cu.key`, for the next sign-in without one.
  So does the identity of this computer when somebody signs in who has another one already: a colleague on a visit. Whoever signs in next with a new account gets it, with friends,
  old clothes and, when the account has none, the cats of `herd-truoc-tai-khoan.txt`. The name has to be typed again.
