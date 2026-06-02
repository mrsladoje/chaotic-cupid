# SNUS — Kolokvijum 2 (27. maj 2026.)
## Haotični kupidon — Softver nadzorno-upravljačkih uređaja

Kreirati **PubSub** aplikaciju koja simulira Haotičnog kupidona. Servis sadrži **2 interfejsa**
— jedan za osobe a drugi za kupidona. Zadatak implementirati u framework-u po želji:
**WCF ili ASP.NET Core**.

### Specifikacija

1. Igrači se prijavljuju za traženje partnera preko metode **`InitSinglePerson`**. Osoba preko
   konzole unosi *username, grad, godine i broj telefona* (ispisati prikladne poruke ukoliko
   korisnik ne unese ništa, karaktere ili negativne brojeve).
2. Kupidon svakih **minut** šalje po jedno ljubavno pismo svim prijavljenim osobama (voditi
   računa da osoba ne dobije pismo od same sebe).
3. Kupidon šalje pisma na osnovu poklapanja osoba ali i nasumičnog faktora. Algoritam po kom
   kupidon šalje pisma:
   - ista lokacija → **+30** poena,
   - slične godine (±2 godine) → **+20** poena,
   - nasumični faktor → **+0–100** poena (koristiti klasu **`RNGCryptoServiceProvider`**),
   - osobi sa najvećim score-om se šalje pismo.
4. Kada pismo stigne do određene osobe, na konzoli se ispisuju detalji osobe od koje je dobila
   pismo uz nasumično dodatu jednu od sledećih poruka:
   - „Radujem se našem susretu!"
   - „Želim da se upoznamo."
   - „Nisam zainteresovan/a za upoznavanje." (u ovom slučaju broj telefona se ne ispisuje).
5. Onemogućiti korisnika da prima druga pisma dok ne potvrdi preko konzole da je primio prethodno.
6. Omogućiti korisniku da blokira određenog user-a (da ne može da dobije pismo od njega) sa
   komandom: **`/block username`**.

---

### English summary

PubSub matchmaker. Persons register (`InitSinglePerson`) via console with validated
username/city/age/phone. A "cupid" background process sends one love letter per minute to every
registered person (never from self). The recipient/match is chosen by score: same city **+30**,
age within **±2 years +20**, cryptographic random **0–100**; highest score wins. On receipt the
client prints the sender's details plus one random tagline (phone hidden for the "not interested"
tagline). A person is locked from new letters until confirming the previous one via console.
`/block username` prevents receiving letters from that user.

---

### Notes on this implementation

- **Framework:** ASP.NET Core + SignalR (cross-platform, runs on macOS). SignalR is the push
  channel that plays the role WCF duplex callbacks would.
- **Two interfaces:** modeled as `IPersonService` (person-facing) and `ICupidService`
  (cupid-facing) in the `Shared` contracts library.
- **`RNGCryptoServiceProvider`** (mandated by req. 3) is obsolete on .NET 8 (SYSLIB0023) but still
  works cross-platform, so it is used literally in `CryptoRandom` with the warning suppressed
  locally. See `README.md`.

> The original PDF spec is kept alongside this file: `SNUS kolokvijum 2 - 2026.pdf`.
