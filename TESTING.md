# TESTING

## Pristup

Testovi su organizovani kao piramida u tri nivoa:

| Nivo | Projekat / kategorija | Broj slučajeva | Šta proverava |
|---|---|---|---|
| Unit | `Assignment.Tests`, `TestCategory=Unit` | 94 | Logiku u izolaciji: napredak thread-a, Total progress, opseg trajanja, redosled To-Do stavki, boje, submit forma |
| Integracioni | `Assignment.Tests`, `TestCategory=Integration` | 12 | Više komponenti zajedno: ViewModel + pravi pozadinski thread-ovi; forma + lista + pravila redosleda |
| UI | `Assignment.UITests`, `TestCategory=UI` | 16 | Pokrenutu aplikaciju, kao korisnik: klik, unos teksta, izbor iz liste, čitanje prikaza |

Kod je pisan tako da se može testirati:

- `ThreadWorker` drži `Duration` i `Elapsed` kao obične propertije, a `Progress` računa iz njih. Tajmer samo poziva `Tick()`. Unit testovi zato postavljaju stanje direktno, bez thread-ova, tajmera i `Thread.Sleep`.
- Random se ubacuje spolja (`Random`). Testovi koriste fiksni seed ili `FakeRandom`, koji vraća granične vrednosti i pamti traženi opseg.
- `LoadersViewModel` ima konstruktore koji thread-ove prave bez pokretanja (unit) ili ih pokreću sa kratkim intervalom, npr. 10 ms umesto 1 s (integracioni).
- Pravilo redosleda (`ToDoOrdering`) i mapiranje prioriteta na boju (`PriorityToBrushConverter.GetColor`) su izdvojeni u čiste funkcije.

## Izabrani alati i zašto

- **MSTest 2.2.10** je već bio u projektu i pokriva sve što treba: `DataRow` za parametrizovane testove, `TestCategory` za razdvajanje nivoa, `TestContext` za dodavanje fajlova. Prelazak na drugi framework ne bi doneo ništa novo.
- **FlaUI.UIA3 4.0.0** je izabran za UI testove. UIA3 najbolje radi sa WPF-om, biblioteka se aktivno održava, podržava .NET Framework 4.8 i radi direktno iz test procesa. WinAppDriver/Appium traže poseban server, a WinAppDriver se više ne razvija.
- **Bez mock biblioteke.** Jedina zavisnost koju treba zameniti je `Random`, a za to je dovoljan mali ručni `FakeRandom`.

UI testovi su organizovani kao page objekti (`LoadersPage`, `ToDoPage`), a lokatori su `AutomationId`-jevi dodati u XAML (`UiIds`).

## Kako se pokreću testovi

**Iz komandne linije**, iz korena repozitorijuma: `.\run-tests.cmd`, omotač za `run-tests.ps1`. Skripta preko `vswhere` pronalazi MSBuild i `vstest.console`, build-uje solution i pokreće izabranu kategoriju:

```
.\run-tests.cmd                                   Unit, zatim Integration, zatim UI
.\run-tests.cmd -Category Unit
.\run-tests.cmd -Category Integration -Repeat 20  provera stabilnosti
.\run-tests.cmd -Category UI -NoBuild
```

Direktno, posle build-a:

```
vstest.console.exe Assignment.Tests\bin\Debug\Assignment.Tests.dll /TestCaseFilter:"TestCategory=Unit"
vstest.console.exe Assignment.Tests\bin\Debug\Assignment.Tests.dll /TestCaseFilter:"TestCategory=Integration"
vstest.console.exe Assignment.UITests\bin\Debug\net48\Assignment.UITests.dll
```

Rezultati (`.trx`) idu u `TestResults\<kategorija>`. Kad UI test padne, automatski se snima screenshot ekrana i prilaže rezultatu testa.

**Code coverage:** `.\run-tests.cmd -Coverage` pokreće unit i integracione testove sa Microsoft Code Coverage-om (ugrađen u Visual Studio, podešavanja u `CodeCoverage.runsettings`). Zatim pomoću ReportGenerator-a pravi HTML izveštaj u `TestResults\Coverage\Report\index.html`. ReportGenerator je lokalni .NET alat (`.config\dotnet-tools.json`) i preuzima se automatski. Meri se samo aplikacija, bez test projekata, generisanog koda, XAML code-behind-a, `App` i `Bootstrapper`-a. Te delove izvršavaju samo UI testovi, koji aplikaciju pokreću kao zaseban proces.

**Iz Visual Studija:** Test Explorer → Group By → Traits, pa pokrenuti željenu kategoriju.

**Preduslovi za UI testove:**
- otključan, interaktivan desktop;
- tokom izvršavanja ne dirati miš ni tastaturu;
- aplikacija se traži u `Assignment\bin\<Configuration>`, a putanja se može zadati i promenljivom `ASSIGNMENT_EXE`, npr. za CI.

`dotnet test` nije korišćen: `Assignment` i `Assignment.Tests` su projekti starog formata (`packages.config`, WPF), koji se pouzdano build-uju samo MSBuild-om iz Visual Studija.

## Stabilnost i nezavisnost

- **Unit testovi** su deterministički: nema pravih thread-ova, tajmera ni pauza, a ceo skup traje ispod sekunde.
- **Integracioni testovi** ne koriste fiksne pauze. Pomoćna metoda `Wait.Until` čeka da se uslov ispuni (timeout 10 s, jasna poruka ako istekne). Posle svakog testa gase se svi thread-ovi. Testovi su pokrenuti više desetina puta zaredom bez greške, i pod opterećenim procesorom.
- **UI testovi:** svaki test pokreće svoju instancu aplikacije i zatvara je, ili ubija proces ako ne odgovara. Testovi čekaju na promenu prikaza umesto fiksnih pauza. Paralelno izvršavanje je zabranjeno (`[assembly: DoNotParallelize]`). Vrednosti na Loaders ekranu se menjaju svake sekunde, pa se Total progress proverava kada je snimak ekrana konzistentan.

## Šta nije pokriveno i zašto

- **Boje stavki na ekranu se ne proveravaju UI testom.** UI Automation ne daje boju pozadine. Mapiranje prioriteta na boju pokrivaju unit i integracioni testovi konvertera. Da je konverter zaista povezan u XAML-u proverava se samo pregledom.
- **Tekst procenata pored progress barova ne čitaju UI testovi.** `TextBlock` unutar `DataTemplate`-a nije dostupan u standardnom UIA prikazu. Testovi čitaju vrednost samih progress barova, a to su isti podaci.
- **Trajanje thread-ova u UI testovima nije podesivo.** Aplikacija koristi prava nasumična trajanja (10–50 s), pa su Loaders UI testovi napisani tako da završe za nekoliko sekundi, pre nego što najkraći thread može da se završi. Ponašanje do samog završetka (100%) pokrivaju integracioni testovi.
- **Zaustavljanje thread-ova pri napuštanju Loaders ekrana** pokriveno je integracionim testom kroz Caliburn životni ciklus, ali ne UI testom.
- **Code coverage ne obuhvata UI testove.** Oni pokreću aplikaciju kao poseban proces. Izveštaj zato pokazuje koliko logike pokrivaju unit i integracioni testovi.
- **`ShellViewModel`** (prebacivanje između ekrana) proveravaju samo UI testovi, pa je u coverage izveštaju nepokriven.
- **CI pipeline (bonus)** nije podešen. `.\run-tests.cmd` vraća izlazni kod različit od 0 kada neki test padne, pa se može direktno pozvati iz CI-ja.

## Pretpostavke

- Završen thread (100%) nije cancelovan, pa se i dalje računa u Total progress.
- Cancel zaustavlja thread, ali on zadržava dostignuti napredak.
- Svaki klik na „Loaders“ pravi nove thread-ove (postojeće ponašanje `ShellViewModel`-a). Thread-ovi prethodnog ekrana se tada gase.
- Stavke istog prioriteta zadržavaju redosled unosa.
- Submit je onemogućen dok ime nije uneto. Prazno ime i ime od samih razmaka nisu dozvoljeni, a razmaci na krajevima imena se uklanjaju.
- Podrazumevani prioritet je 1. Posle submit-a polje za ime se prazni, a izabrani prioritet ostaje.

## Uočeni problemi u polaznom projektu

- `Assignment.Tests.csproj` je uvozio MSTest adapter iz `build\net461`, a paket ima samo `net45`/`net46`. Adapter se nije kopirao, pa se nijedan test nije izvršavao. Ispravljeno na `net46`.
- DLL-ovi u `packages` raspakovani iz arhive bili su označeni kao „preuzeti sa interneta“, pa Visual Studio nije hteo da učita adapter. Rešenje: `Get-ChildItem -Recurse | Unblock-File`.
- `TextBox` za ime je bio vezan sa `Mode=OneWayToSource`, pa forma nije mogla da isprazni polje posle submit-a. Promenjeno u `TwoWay`.
- `SelectedPriority` je počinjao od 0, vrednosti koje nema u listi, pa je padajuća lista bila prazna.
- `RelayCommand` nije podržavao `CanExecute`, pa Submit nije mogao da se onemogući. Dodat je opcioni uslov, a postojeći pozivi rade kao i pre.
- Stavke `ItemsControl`-a nisu vidljive kroz UI Automation. To-Do lista je zato `ListBox`, sa istim izgledom i bez vizuelne selekcije.
