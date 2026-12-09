# Inštalácia doplnku ExcelApiPoc 1.3.2

Pokyny pre audítora. Inštalačný balík: ExcelApiPoc.AddIn-1.3.2-x64.zip. Doplnok sa inštaluje pre aktuálne prihláseného používateľa Windows.

## Pred inštaláciou

Potrebujete Windows, 64-bitový Microsoft 365 Excel a .NET Framework 4.8. Počítač musí mať prístup k firemnému API cez kancelársku sieť alebo príslušné VPN pripojenie. Inštalácia spravidla nevyžaduje oprávnenia správcu.

Správca musí vopred nasadiť zodpovedajúcu verziu API a databázové zmeny. Inštalátor doplnku tieto serverové súčasti neaktualizuje.

## Inštalácia alebo aktualizácia

1. Uložte otvorené zošity a zatvorte všetky okná Excelu.

2. Rozbaľte celý dodaný súbor ZIP do lokálneho priečinka. Nespúšťajte inštalátor priamo zo súboru ZIP.

3. V rozbalenom priečinku spustite Install.cmd. Počkajte na správu o úspešnej inštalácii. Ak nastane chyba, uložte jej presné znenie a obráťte sa na správcu.

4. Spustite Excel a skontrolujte, či sa zobrazuje karta API PoC.

5. Otvorte Settings (Nastavenia). Overte, že zobrazená verzia je 1.3.2 a adresa API zodpovedá údajom od správcu. Spustite Test connection (Test pripojenia). Existujúce nastavenia sa pri aktualizácii zachovajú.

6. Vytvorte skúšobný auditný zošit. Potom Excel zatvorte a znovu otvorte, aby ste overili aj opätovné načítanie doplnku.

## Čo sa nainštaluje

Doplnok sa uloží do %LOCALAPPDATA%\ExcelApiPoc\AddIn\1.3.2. Existujúce nastavenia a lokálne uložené údaje API sa zachovajú. Prevodník ConvertToIfoSoft_v3.xlsm je samostatný zošit; tento inštalátor ho nenainštaluje ani neupraví.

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

1. Kliknite na Create missing account sheets. Doplnok pripraví aj existujúce účtové listy. Ak chýba riadok Zaver, vloží ho za hodnotiace riadky. Existujúce závery a hodnotiace texty zachová. Záver zapisujte do stĺpca D vedľa označenia Zaver alebo Záver.
2. Zdrojový auditný zošit uložte. Cieľový pracovný zošit audítora musí byť v tom istom priečinku. Pred prvým uložením zdroja je tlačidlo exportu neaktívne.
3. V aktívnom zdrojovom zošite kliknite na Export account conclusions a vyberte cieľový zošit. Doplnok skontroluje pripravenosť oboch zošitov.
4. Ak je potrebná aktualizácia, zobrazí dotknuté zošity a počet neprázdnych buniek komentárov alebo odkazov, ktoré nahradí vzorcami. **No** zruší export bez úprav obsahu. **Yes** povolí aktualizáciu a export. Pred úpravami sa vytvoria záložné kópie všetkých zošitov vyžadujúcich aktualizáciu; ak zálohovanie zlyhá, aktualizácia sa nevykoná.
5. Aktualizácia zdroja zachová závery na účtových listoch. Aktualizácia cieľa môže nahradiť pôvodné komentáre; nájdete ich v záložnej kópii. Doplní tabuľku AuditAccountConclusions, účty z dostupných rozbaľovacích zoznamov a vzorce záverov a odkazov v rozpoznaných sekciách.
6. Export prenesie hodnoty podľa čísla účtu. Účty chýbajúce v cieľovej tabuľke preskočí a uvedie v správe. **Prázdny zdrojový záver vymaže zodpovedajúci cieľový text.** Novovytvorený riadok Zaver je prázdny, kým ho audítor nevyplní. Úplne prázdne riadky cieľovej tabuľky neprekážajú; riadok s obsahom bez čísla účtu je potrebné opraviť.
7. Skontrolujte výslednú správu: počet prenesených a prázdnych záverov, preskočené účty, vykonané aktualizácie, umiestnenie záloh a časy jednotlivých krokov. Záloha má v názve `.before-conclusion-upgrade-` a je v rovnakom priečinku ako pôvodný zošit.
8. V tabuľke použite Otvoriť zdroj; v pracovných listoch šípku ↗ vedľa záveru. Oba odkazy majú viesť na správny zdrojový záver. Skontrolujte aspoň dva účty s odlišným textom.
9. Uložte oba zošity, zatvorte ich, znovu otvorte a overte odkazy. Export zošity automaticky neukladá. Pri ďalšom exporte pripravených zošitov sa aktualizácia ani zálohovanie neopakuje.

## Skryté údaje a odkazy

Zdroj obsahuje veľmi skrytý list _AccountConclusions s tabuľkou AuditAccountConclusionSources. Slúži na rýchly prenos; audítor ho nemusí zobrazovať ani upravovať. Technické názvy buniek záverov sú skryté aj v Správcovi názvov. Existujúce nesprávne vzorce indexu sa opravia automaticky.

Odkazy používajú pomenovanú bunku záveru, aby sa zachovali pri vložení riadkov. Pri presúvaní zachovajte oba zošity v spoločnom priečinku. Po premenovaní zdrojového zošita alebo účtového listu zopakujte export. Zmenený záver sa do cieľa prenesie až ďalším exportom.

## Ak nastane problém

Zaznamenajte celé chybové hlásenie. Ak správa upozorňuje na čiastočné zmeny, neukladajte ich bez kontroly; pôvodný stav nájdete v uvedených zálohách. Zálohy sa neobnovujú automaticky. Ochranu hárkov alebo štruktúry zošita riešte so správcom. Neupravujte technické tabuľky a názvy naslepo.

Časy v správe nezahŕňajú výber súboru ani rozhodovanie v potvrdzovacom okne. Otváranie rozsiahleho cieľového zošita môže trvať dlhšie než samotný prenos.

Aktualizácia z funkčnej verzie 1.3.1 na 1.3.2 nevyžaduje nové zmeny API, databázy ani prevodníka. Inštalátor nemení pracovné zošity; ich prípadnú aktualizáciu ponúkne doplnok až pri exporte záverov.
