# Inštalácia doplnku ExcelApiPoc 1.3.1

Pokyny pre audítora. Inštalačný balík: ExcelApiPoc.AddIn-1.3.1-x64.zip. Doplnok sa inštaluje pre aktuálne prihláseného používateľa Windows.

## Pred inštaláciou

Potrebujete Windows, 64-bitový Microsoft 365 Excel a .NET Framework 4.8. Počítač musí mať prístup k firemnému API cez kancelársku sieť alebo príslušné VPN pripojenie. Inštalácia spravidla nevyžaduje oprávnenia správcu.

Správca musí vopred nasadiť zodpovedajúcu verziu API a databázové zmeny. Inštalátor doplnku tieto serverové súčasti neaktualizuje.

## Inštalácia alebo aktualizácia

1. Uložte otvorené zošity a zatvorte všetky okná Excelu.

2. Rozbaľte celý dodaný súbor ZIP do lokálneho priečinka. Nespúšťajte inštalátor priamo zo súboru ZIP.

3. V rozbalenom priečinku spustite Install.cmd. Počkajte na správu o úspešnej inštalácii. Ak nastane chyba, uložte jej presné znenie a obráťte sa na správcu.

4. Spustite Excel a skontrolujte, či sa zobrazuje karta API PoC.

5. Otvorte Settings (Nastavenia). Overte, že zobrazená verzia je 1.3.1 a adresa API zodpovedá údajom od správcu. Spustite Test connection (Test pripojenia). Existujúce nastavenia sa pri aktualizácii zachovajú.

6. Vytvorte skúšobný auditný zošit. Potom Excel zatvorte a znovu otvorte, aby ste overili aj opätovné načítanie doplnku.

## Čo sa nainštaluje

Doplnok sa uloží do %LOCALAPPDATA%\ExcelApiPoc\AddIn\1.3.1. Existujúce nastavenia a lokálne uložené údaje API sa zachovajú. Prevodník ConvertToIfoSoft_v3.xlsm je samostatný zošit; tento inštalátor ho nenainštaluje ani neupraví.

## Návrat k predchádzajúcej verzii alebo odinštalovanie

Zatvorte Excel. Na návrat použite Rollback.cmd; predchádzajúca nainštalovaná verzia musí byť ešte dostupná v počítači. Na odinštalovanie použite Uninstall.cmd. Nastavenia a lokálne uložené údaje sa štandardne zachovajú. Predchádzajúci inštalačný balík si ponechajte až do overenia novej verzie.

# Prvé použitie a účtovné obdobie

## Import súborov z prevodníka

1. Na karte API PoC otvorte Create Audit Workbook (Vytvoriť auditný zošit).

2. Do Accounting journal vyberte U_DENNIK_<ICO>_<rok>.CSV a do General ledger vyberte HL_KNIHA_<ICO>_<rok>.CSV z toho istého exportu. Súbory ConversionSummary, Reconciliation, DocumentCheck a SourceRows slúžia na kontrolu; nevyberajte ich ako účtovný denník.

3. Zvoľte Technical type: CSV a Accounting format: IfoSoft. Ak nemáte súbor účtovného rozvrhu, pole Accounting framework ponechajte prázdne.

4. Skontrolujte IČO a Fiscal year. Pri kalendárnom roku ponechajte Custom accounting period nezačiarknuté.

5. Pri hospodárskom roku začiarknite Custom accounting period a zadajte presný začiatok a koniec. Pre obdobie 01.10.2025–30.09.2026 zadajte Fiscal year: 2026, From: 01.10.2025 a To: 30.09.2026. Údaje musia súhlasiť s nastaveniami prevodníka.

6. Kliknite na Continue, prečítajte si upozornenia a počkajte na dokončenie. Zošit uložte pod názvom, ktorý obsahuje klienta a obdobie.

## Čo znamená vlastné účtovné obdobie

Do výpočtu patria dátumy od začiatku do konca zadaného obdobia vrátane oboch hraničných dní. Pôvodné dátumy zápisov sa nemenia. Rok označuje kalendárny rok, v ktorom sa obdobie končí. Vyhľadanie výpočtovej šablóny v RegisterUZ vyžaduje začiatok prvým a koniec posledným dňom mesiaca.

Ak aktuálna závierka nie je dostupná, API môže určiť vhodnú výpočtovú šablónu z predchádzajúcej závierky. List Calculation Basis uvádza pôvod šablóny. Sumy predchádzajúcej závierky sa nepoužijú ako oficiálne hodnoty aktuálneho obdobia; takéto porovnanie zostane nedostupné.

## Kontrola vytvoreného zošita

V Accounting Journal overte počet záznamov, rozsah dátumov a ich zahrnutie do výpočtu. V Account Summary skontrolujte rozdiely oproti hlavnej knihe. V Analytical Mapping doplňte požadované analytické priradenia. Úspešné vytvorenie výkazu neznamená, že všetky rozdiely boli vyriešené.

Zošit uložte, zatvorte a znovu otvorte. Spustite Recalculate General Ledger from Accounting Journal a overte, že bez zmeny údajov zostali výsledky rovnaké. Nový zošit uchováva vlastné obdobie aj pre prepočet. Starší zošit bez týchto údajov používa kalendárny rok; pri nesprávnom pôvodnom importe vytvorte nový zošit zo zdrojových súborov.

Ak sa objaví chyba, pošlite správcovi presné znenie alebo podrobnosti chyby, verziu doplnku, IČO, zvolené obdobie a názvy vstupných súborov. Pôvodné zdrojové súbory ponechajte nezmenené.

## Prenos záverov účtov do pracovného zošita audítora

1. Kliknite na Create missing account sheets. Nové účtové listy obsahujú za štyrmi hodnotiacimi riadkami riadok Zaver v stĺpci A. Záver zapíšte do stĺpca D. V starších účtových listoch doplňte tento riadok ručne; podporovaný je aj názov Záver.
2. Auditný zošit uložte. Pripravený pracovný zošit audítora s tabuľkou AuditAccountConclusions musí byť v tom istom priečinku. Tento zošit sa distribuuje samostatne a inštalátor ho nemení.
3. V aktívnom auditnom zošite kliknite na Export account conclusions a vyberte pracovný zošit audítora. Pred prvým uložením auditného zošita je tlačidlo neaktívne.
4. Závery a odkazy sa prenesú podľa čísla účtu. Účty, ktoré v cieľovej tabuľke chýbajú, sa preskočia a uvedú v informačnej správe. Nové riadky sa automaticky nepridávajú. Prázdny zdrojový záver vymaže zodpovedajúci cieľový text. Ostatné účty zostanú nezmenené.
5. Skontrolujte a uložte oba zošity. Prenos ich automaticky neukladá. V tabuľke použite Otvoriť zdroj; v pripravených pracovných listoch použite šípku ↗ vedľa záveru. Odkaz vedie na zdrojovú bunku záveru.
6. Pri presúvaní zachovajte oba zošity v spoločnom priečinku. Po premenovaní zdrojového zošita zopakujte export, aby sa odkazy aktualizovali.

Aktualizácia z funkčnej verzie 1.3.0 na 1.3.1 nevyžaduje nové zmeny API ani databázy. Po inštalácii overte verziu 1.3.1 v Settings a skúšobný prenos vrátane otvorenia odkazu.
