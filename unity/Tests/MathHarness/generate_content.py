"""Original LUMEN mathematics tasks; source authoring + independent numeric proof checks.

Only the thematic scope comes from the linked SPU standard. Prompts and worked
solutions are original. Grade assignments include deliberate revision topics.
"""
from pathlib import Path
from fractions import Fraction
import ast
import argparse
import json
import hashlib
import math
import operator
import re

ROOT = Path(__file__).resolve().parents[2]
SOURCE = 'https://www.statpedu.sk/files/articles/dokumenty/inovovany-statny-vzdelavaci-program/matematika_nsv_2014.pdf'
STRANDS = [
    ('Čísla a zlomky', 'Zlomky, celé čísla, racionálne čísla, mocniny a odmocniny.'),
    ('Percentá a pomer', 'Percentá, pomer, mierka, priama a nepriama úmernosť.'),
    ('Výrazy a rovnice', 'Poradie operácií, výrazy s premennou, lineárne rovnice a nerovnice.'),
    ('Geometria', 'Obvody, obsahy, objemy, Pytagorova veta a priestorová predstavivosť.'),
    ('Dáta a pravdepodobnosť', 'Kombinatorika, priemer, pravdepodobnosť, štatistika a grafy.'),
    ('Matematika v praxi', 'Slovné úlohy, jednotky, rozpočty a matematické rozhodovanie v živote.'),
]
ROWS = []

def q(grade, strand, prompt, correct, distractors, explanation, expression=None):
    index = 1 + sum(r['Grade'] == grade and r['Subject'] == strand for r in ROWS)
    position = (index - 1 + strand * 6 + grade) % 4
    options = list(map(str, distractors))
    options.insert(position, str(correct))
    row = dict(Id=f'math-g{grade}-s{strand}-{index:02}', Grade=grade,
               Subject=strand, AgeBand=2, Difficulty=[1, 2, 2, 3, 3, 4, 3, 4, 2, 3, 2, 4][index-1],
               SectionId=f'section-{strand}', Prompt=prompt, Options=options,
               CorrectOption=position, Explanation=explanation, SourceUrl=SOURCE)
    if expression:
        row['MathProof'] = expression
    ROWS.append(row)

# Grade 7: fractions, percentages, proportional reasoning, arithmetic,
# cuboids/cubes, systematic counting and everyday applications.
q(7,0,'Iskra prešla 1/4 trasy ráno a 1/2 trasy popoludní. Akú časť trasy prešla spolu?', '3/4',['2/6','1/8','1/4'],'Prevedieme 1/2 na 2/4. Potom 1/4 + 2/4 = 3/4 trasy.', '1/4+1/2')
q(7,0,'V zásobníku bolo 3/5 litra vody. Volt odobral 1/10 litra. Koľko litra zostalo?', '1/2',['2/5','1/10','7/10'],'Spoločný menovateľ je 10: 3/5 = 6/10. Odčítame 6/10 − 1/10 = 5/10 = 1/2 litra.', '3/5-1/10')
q(7,0,'Koľko je 2/3 z 9/10 kilogramu krmiva?', '3/5',['11/13','2/5','3/10'],'Násobíme čitatele aj menovatele: (2 × 9)/(3 × 10) = 18/30. Po skrátení šiestimi je výsledok 3/5 kg.', '(2/3)*(9/10)')
q(7,0,'Vypočítaj podiel 7/8 : 7/12.', '3/2',['1/2','7/20','2/3'],'Delenie zlomkom zmeníme na násobenie jeho prevrátenou hodnotou: 7/8 × 12/7 = 12/8 = 3/2.', '(7/8)/(7/12)')
q(7,0,'Aký nepravý zlomok zodpovedá zmiešanému číslu 2 a 1/4?', '9/4',['3/4','8/4','5/4'],'Dve celé sú 8/4. Po pridaní 1/4 dostaneme 9/4; rovnako (2 × 4 + 1)/4.', '2+1/4')
q(7,0,'Zapíš desatinné číslo 0,375 ako zlomok v základnom tvare.', '3/8',['3/5','5/8','37/100'],'0,375 = 375/1000. Čitateľa aj menovateľa vydelíme 125 a dostaneme 3/8.', '375/1000')

q(7,1,'Z 240 kryštálov si Astra odloží 25 %. Koľko kryštálov si odloží?', '60',['25','48','80'],'25 % je jedna štvrtina. Vypočítame 240 : 4 = 60 kryštálov.', '240*25/100')
q(7,1,'Batoh stál 150 mincí. Po zlacnení o 20 % stojí koľko mincí?', '120',['130','30','180'],'Zľava je 0,20 × 150 = 30 mincí. Nová cena je 150 − 30 = 120 mincí.', '150*(1-20/100)')
q(7,1,'V zbierke je 24 červených a 16 modrých kameňov. Aký je pomer červených k modrým v základnom tvare?', '3 : 2',['2 : 3','4 : 3','3 : 5'],'Obe časti pomeru 24 : 16 vydelíme číslom 8. Výsledok je 3 : 2; na poradí farieb záleží.')
q(7,1,'Rozdeľ 50 mincí v pomere 2 : 3. Koľko mincí dostane menší diel?', '20',['25','30','10'],'Spolu je 2 + 3 = 5 dielov. Jeden diel je 50 : 5 = 10 a menšia časť má 2 × 10 = 20 mincí.', '50*2/(2+3)')
q(7,1,'Na mape s mierkou 1 : 25 000 meria chodník 4 cm. Koľko kilometrov meria v skutočnosti?', '1',['0,1','10','100'],'Skutočná dĺžka je 4 × 25 000 = 100 000 cm. Keďže 100 000 cm = 1 km, chodník meria 1 km.', '4*25000/100000')
q(7,1,'Štyri rovnaké čerpadlá naplnia nádrž za 6 hodín. Za koľko hodín ju naplní šesť takých čerpadiel?', '4',['9','6','3'],'Ide o nepriamu úmernosť: potrebujeme 4 × 6 = 24 čerpadlohodín. Šesť čerpadiel bude pracovať 24 : 6 = 4 hodiny.', '4*6/6')

q(7,2,'Akú hodnotu má výraz (18 − 6) : 3 + 2?', '6',['4','8','2'],'Najprv zátvorka: 18 − 6 = 12. Potom delenie 12 : 3 = 4 a nakoniec sčítanie 4 + 2 = 6.', '(18-6)/3+2')
q(7,2,'Tri rovnaké balíčky obsahujú spolu 42 semienok. Koľko je v jednom balíčku?', '14',['12','21','39'],'Celkový počet rozdelíme na tri rovnaké časti: 42 : 3 = 14 semienok v balíčku.', '42/3')
q(7,2,'Neznáme číslo vynásobíme piatimi a pripočítame 8. Dostaneme 43. Ktoré číslo sme použili?', '7',['5','9','11'],'Riešime odzadu: od 43 odčítame 8, dostaneme 35. Následne 35 : 5 = 7. Skúška: 5 × 7 + 8 = 43.', '(43-8)/5')
q(7,2,'Vypočítaj 4 × (9 − 3) − 2 × 5.', '14',['110','20','24'],'V zátvorke je 6. Násobenia dajú 4 × 6 = 24 a 2 × 5 = 10. Rozdiel 24 − 10 = 14.', '4*(9-3)-2*5')
q(7,2,'Doplň chýbajúce číslo: 3/4 + ? = 5/4.', '1/2',['2','1/4','3/2'],'Od celkového súčtu odčítame známu časť: 5/4 − 3/4 = 2/4 = 1/2.', '5/4-3/4')
q(7,2,'Na dvoch misiach získaš rovnako mincí. Po pridaní bonusu 15 máš 71 mincí. Koľko dala jedna misia?', '28',['43','56','35'],'Bez bonusu zostáva 71 − 15 = 56 mincí. Dve rovnaké misie priniesli každá 56 : 2 = 28 mincí.', '(71-15)/2')

q(7,3,'Kváder má rozmery 4 dm, 3 dm a 2 dm. Aký je jeho objem v dm³?', '24',['9','18','48'],'Objem kvádra je súčin dĺžky, šírky a výšky: V = 4 × 3 × 2 = 24 dm³.', '4*3*2')
q(7,3,'Kocka má hranu 4 cm. Aký je jej povrch v cm²?', '96',['16','64','48'],'Jedna stena má obsah 4 × 4 = 16 cm². Kocka má šesť stien, preto S = 6 × 16 = 96 cm².', '6*4*4')
q(7,3,'Koľko dm³ predstavuje 2 500 cm³?', '2,5',['25','0,25','250'],'Platí 1 dm³ = 1 000 cm³. Vydelíme 2 500 : 1 000 = 2,5 dm³.', '2500/1000')
q(7,3,'Kváder má hrany 6 cm, 3 cm a 2 cm. Aký je jeho povrch v cm²?', '72',['36','66','108'],'Povrch je 2(ab + ac + bc). Dosadíme 2(6 × 3 + 6 × 2 + 3 × 2) = 2(18 + 12 + 6) = 72 cm².', '2*(6*3+6*2+3*2)')
q(7,3,'Štvorcový výbeh má obvod 36 m. Aký má obsah v m²?', '81',['9','144','72'],'Obvod štvorca je 4a, preto a = 36 : 4 = 9 m. Obsah je a² = 9 × 9 = 81 m².', '(36/4)*(36/4)')
q(7,3,'Stavba pozostáva z troch kociek s hranou 2 dm, bez prekrývania. Aký je jej objem v dm³?', '24',['12','18','8'],'Jedna kocka má objem 2³ = 8 dm³. Tri kocky spolu majú 3 × 8 = 24 dm³; ich usporiadanie objem nemení.', '3*2*2*2')

q(7,4,'Máš tri rôzne tričká a dvoje rôzne nohavice. Koľko rôznych dvojíc oblečenia môžeš vytvoriť?', '6',['5','3','9'],'Ku každému z troch tričiek patria dve možnosti nohavíc. Použijeme pravidlo súčinu: 3 × 2 = 6.', '3*2')
q(7,4,'Koľkými spôsobmi sa môžu Iskra, Volt a Astra postaviť do radu, každý práve raz?', '6',['3','9','12'],'Na prvé miesto sú tri možnosti, na druhé dve a na posledné jedna. Spolu 3 × 2 × 1 = 6 poradí.', '3*2*1')
q(7,4,'Dvojmiestny kód tvoríš z číslic 1, 2 a 3. Číslice sa môžu opakovať. Koľko kódov existuje?', '9',['6','3','12'],'Pre prvé miesto sú tri možnosti a pre druhé tiež tri. Vypočítame 3 × 3 = 9, vrátane kódov 11, 22 a 33.', '3*3')
q(7,4,'Zo štyroch petov vyberáš dvojicu. Na poradí nezáleží. Koľko rôznych dvojíc môžeš vybrať?', '6',['12','8','4'],'Usporiadaných výberov je 4 × 3 = 12. Každú dvojicu sme spočítali dvakrát, preto 12 : 2 = 6.', '4*3/2')
q(7,4,'V tabuľke je 6 červených a 4 modré kryštály. Akú časť všetkých záznamov tvoria červené?', '3/5',['2/5','3/2','1/2'],'Spolu je 6 + 4 = 10 kryštálov. Červené tvoria 6/10 = 3/5 všetkých záznamov.', '6/(6+4)')
q(7,4,'Z písmen A, B a C tvoríš dvojpísmenové značky bez opakovania. Koľko značiek môžeš vytvoriť?', '6',['3','9','12'],'Prvé písmeno vyberieme tromi spôsobmi. Po jeho použití ostávajú dve možnosti, teda 3 × 2 = 6 značiek.', '3*2')

q(7,5,'Výprava meria 2,5 km. Koľko metrov prejdeš?', '2500',['250','25','25000'],'Jeden kilometer má 1 000 metrov. Násobíme 2,5 × 1 000 = 2 500 m.', '2.5*1000')
q(7,5,'V troch fľašiach po 1 liter a jednej po 0,5 litra je spolu koľko litrov?', '3,5',['3,05','4','0,35'],'Tri litrové fľaše obsahujú 3 l. Pripočítame 0,5 l a dostaneme 3,5 l.', '3*1+0.5')
q(7,5,'Kúpiš tri balenia krmiva po 2,40 € a hračku za 1,80 €. Koľko zaplatíš v eurách?', '9',['7,2','8,4','10,8'],'Krmivo stojí 3 × 2,40 = 7,20 €. Po pridaní hračky 7,20 + 1,80 = 9,00 €.', '3*2.4+1.8')
q(7,5,'Vozidlo prejde 180 km za 2,5 hodiny rovnomernou rýchlosťou. Aká je rýchlosť v km/h?', '72',['75','45','90'],'Rýchlosť vypočítame ako dráhu delenú časom: v = 180 : 2,5 = 72 km/h.', '180/2.5')
q(7,5,'Obdĺžnikový výbeh 12 m × 8 m oplotíš, ale necháš otvor široký 2 m. Koľko metrov plota potrebuješ?', '38',['40','96','36'],'Obvod je 2(12 + 8) = 40 m. Odčítame dvojmetrový otvor: 40 − 2 = 38 m plota.', '2*(12+8)-2')
q(7,5,'Na štyri porcie krmiva potrebuješ 300 g zmesi. Koľko gramov potrebuješ na desať rovnakých porcií?', '750',['600','1200','450'],'Jedna porcia má 300 : 4 = 75 g. Na desať porcií treba 75 × 10 = 750 g.', '300/4*10')

# Grade 8: signed numbers, continued proportional reasoning, variables,
# planar figures/circles/prisms, probability and statistical summaries.
q(8,0,'Vypočítaj −7 + 12.', '5',['−5','19','−19'],'Od čísla −7 sa posunieme o 12 doprava po číselnej osi. Dostaneme číslo 5.', '-7+12')
q(8,0,'Koľko je (−4) × (−6)?', '24',['−24','10','−10'],'Súčin dvoch záporných čísel je kladný. Vypočítame 4 × 6 = 24.', '(-4)*(-6)')
q(8,0,'Vypočítaj −18 : 3 + 5.', '−1',['1','−11','−6'],'Najprv delenie: −18 : 3 = −6. Potom −6 + 5 = −1.', '-18/3+5')
q(8,0,'Ktoré číslo je opačné k číslu −2,5?', '2,5',['−2,5','0,4','−0,4'],'Opačné čísla majú súčet nula. K číslu −2,5 je preto opačné číslo 2,5.', '-(-2.5)')
q(8,0,'Ráno bolo −8 °C. Teplota stúpla o 13 °C a večer klesla o 6 °C. Koľko °C bolo večer?', '−1',['1','−27','11'],'Zmeny zapíšeme ako −8 + 13 − 6. Najprv je 5 °C, po poklese o 6 °C je −1 °C.', '-8+13-6')
q(8,0,'Vypočítaj −3/4 + 5/8.', '−1/8',['1/8','−1/4','1/4'],'Prevedieme −3/4 na −6/8. Sčítaním −6/8 + 5/8 dostaneme −1/8.', '-3/4+5/8')

q(8,1,'Cena 100 mincí sa zvýši o 10 % a potom zníži o 10 % z novej ceny. Aká je konečná cena?', '99',['100','90','101'],'Po zdražení je cena 110. Desať percent zo 110 je 11, preto nová cena je 110 − 11 = 99 mincí.', '100*1.1*0.9')
q(8,1,'Cena vrátane 20 % dane je 60 €. Aká je cena bez dane v eurách?', '50',['48','40','72'],'Cena s daňou predstavuje 120 % základu. Základ vypočítame 60 : 1,20 = 50 €.', '60/1.2')
q(8,1,'Tri diely zmesi vážia 18 g. Koľko gramov váži päť takých dielov?', '30',['25','15','108'],'Jeden diel váži 18 : 3 = 6 g. Päť dielov váži 5 × 6 = 30 g.', '18/3*5')
q(8,1,'Priama úmernosť má predpis y = 2,5x. Aké je y pri x = 8?', '20',['10,5','3,2','16'],'Do predpisu dosadíme x = 8: y = 2,5 × 8 = 20.', '2.5*8')
q(8,1,'Dvaja rovnako výkonní stavitelia dokončia úlohu za 8 hodín. Koľko hodín potrebujú štyria pri rovnakom tempe?', '4',['16','8','2'],'Práca predstavuje 2 × 8 = 16 človekohodín. Pri štyroch staviteľoch trvá 16 : 4 = 4 hodiny.', '2*8/4')
q(8,1,'Skutočná dĺžka je 50 m. Koľko centimetrov meria na pláne s mierkou 1 : 1 000?', '5',['50','0,5','500'],'Najprv 50 m = 5 000 cm. Na pláne je dĺžka 5 000 : 1 000 = 5 cm.', '50*100/1000')

q(8,2,'Vypočítaj hodnotu výrazu 3x + 2x − 4 pre x = 3.', '11',['9','15','1'],'Spojíme rovnaké členy: 3x + 2x = 5x. Pre x = 3 dostaneme 5 × 3 − 4 = 11.', '3*3+2*3-4')
q(8,2,'Akú hodnotu má výraz 2(x + 3) pre x = 4?', '14',['11','10','8'],'Najprv dosadíme: 2(4 + 3). Zátvorka má hodnotu 7, preto výsledok je 2 × 7 = 14.', '2*(4+3)')
q(8,2,'Ktorý výraz vyjadruje trojnásobok čísla x zväčšený o 2?', '3x + 2',['3(x + 2)','x + 6','2x + 3'],'Trojnásobok x zapíšeme ako 3x. Zväčšenie o 2 znamená pripočítať 2, takže dostaneme 3x + 2.')
q(8,2,'Uprav výraz 6a − 2a + 5.', '4a + 5',['4a + 3','8a + 5','9a'],'Sčítavať možno členy s rovnakou premennou: 6a − 2a = 4a. Konštanta 5 zostáva samostatne, výsledok je 4a + 5.')
q(8,2,'Za vstup zaplatíš 5 € a za každú jazdu 3 €. Tri jazdy aj vstup spolu stoja koľko eur?', '14',['15','24','9'],'Celkovú cenu vyjadruje 5 + 3n. Pre n = 3 je to 5 + 3 × 3 = 14 €.', '5+3*3')
q(8,2,'Volt si myslí číslo. Po odčítaní 7 a vydelení výsledku tromi dostane 5. Aké číslo si myslí?', '22',['8','12','36'],'Použijeme opačné operácie v opačnom poradí: 5 × 3 = 15 a 15 + 7 = 22. Skúška: (22 − 7) : 3 = 5.', '5*3+7')

q(8,3,'Rovnobežník má stranu 8 cm a príslušnú výšku 5 cm. Aký je jeho obsah v cm²?', '40',['26','20','80'],'Obsah rovnobežníka je základňa krát príslušná výška: S = 8 × 5 = 40 cm².', '8*5')
q(8,3,'Trojuholník má základňu 14 cm a príslušnú výšku 6 cm. Aký má obsah v cm²?', '42',['84','20','40'],'Obsah trojuholníka je polovica súčinu základne a výšky: S = 14 × 6 : 2 = 42 cm².', '14*6/2')
q(8,3,'Lichobežník má základne 8 cm a 14 cm, výšku 5 cm. Aký má obsah v cm²?', '55',['110','35','70'],'Použijeme S = (a + c)v/2. Dosadíme (8 + 14) × 5 : 2 = 22 × 5 : 2 = 55 cm².', '(8+14)*5/2')
q(8,3,'Kruh má polomer 5 cm. Použi π = 3,14. Aký má obsah v cm²?', '78,5',['31,4','15,7','157'],'Obsah kruhu je S = πr². Dosadíme 3,14 × 5² = 3,14 × 25 = 78,5 cm².', '3.14*5*5')
q(8,3,'Kružnica má polomer 4 m. Použi π = 3,14. Aká je jej dĺžka v metroch?', '25,12',['12,56','50,24','16'],'Dĺžka kružnice je o = 2πr. Teda 2 × 3,14 × 4 = 25,12 m.', '2*3.14*4')
q(8,3,'Hranol má obsah podstavy 12 dm² a výšku 7 dm. Aký je jeho objem v dm³?', '84',['19','42','168'],'Objem hranola je obsah podstavy krát výška: V = 12 × 7 = 84 dm³.', '12*7')

q(8,4,'Za štyri kolá si získal 4, 6, 8 a 10 bodov. Aký je aritmetický priemer?', '7',['6','8','28'],'Súčet bodov je 4 + 6 + 8 + 10 = 28. Delíme počtom štyroch kôl: 28 : 4 = 7.', '(4+6+8+10)/4')
q(8,4,'Vo vrecku sú 3 červené a 5 modrých guličiek. Aká je pravdepodobnosť vytiahnutia červenej pri rovnakých šanciach guličiek?', '3/8',['3/5','5/8','1/3'],'Spolu je 8 rovnako možných guličiek a červené sú 3. Pravdepodobnosť je 3/8.', '3/(3+5)')
q(8,4,'Aká je pravdepodobnosť párneho čísla na spravodlivej šesťstennej kocke?', '1/2',['1/6','2/3','1/3'],'Párne výsledky sú 2, 4 a 6: tri zo šiestich možností. Podiel 3/6 zjednodušíme na 1/2.', '3/6')
q(8,4,'Hodíme dvoma nezávislými spravodlivými mincami. Aká je pravdepodobnosť dvoch hláv?', '1/4',['1/2','3/4','1/3'],'Štyri rovnako pravdepodobné možnosti sú HH, HZ, ZH a ZZ. Dve hlavy má práve jedna, preto 1/4.', '1/2*1/2')
q(8,4,'Z 30 odpovedí bolo 12 správnych. Koľko percent odpovedí bolo správnych?', '40',['12','30','60'],'Podiel správnych odpovedí je 12/30 = 0,4. Na percentá ho prevedieme násobením 100: 40 %.', '12/30*100')
q(8,4,'V súbore bodov 2, 7, 4, 9, 5 urč rozdiel najväčšej a najmenšej hodnoty.', '7',['5','9','11'],'Najväčší počet bodov je 9 a najmenší 2. Ich rozdiel je 9 − 2 = 7 bodov.', '9-2')

q(8,5,'Z rozpočtu 70 € minieš 15 € a potom 2 balenia po 12 €. Koľko eur ti zostane?', '31',['43','19','37'],'Najprv dve balenia stoja 2 × 12 = 24 €. Celkové výdavky sú 15 + 24 = 39 €, zvyšok 70 − 39 = 31 €.', '70-15-2*12')
q(8,5,'Vlak ide rovnomerne 72 km/h. Koľko kilometrov prejde za 25 minút?', '30',['25','36','1800'],'Čas 25 minút je 25/60 hodiny. Dráha s = vt = 72 × 25/60 = 30 km.', '72*25/60')
q(8,5,'Koľko cm² je 2,4 m²?', '24000',['240','2400','240000'],'Keďže 1 m = 100 cm, platí 1 m² = 10 000 cm². Teda 2,4 × 10 000 = 24 000 cm².', '2.4*10000')
q(8,5,'Chodník je na pláne s mierkou 1 : 500 dlhý 7,2 cm. Aká je skutočná dĺžka v metroch?', '36',['3,6','360','72'],'Skutočná dĺžka je 7,2 × 500 = 3 600 cm. Po delení 100 získame 36 m.', '7.2*500/100')
q(8,5,'Trojuholníkový záhon má obsah 36 m² a základňu 9 m. Aká je výška na túto základňu v metroch?', '8',['4','12','6'],'Zo vzorca S = av/2 vyjadríme v = 2S/a. Dosadíme 2 × 36 : 9 = 8 m.', '2*36/9')
q(8,5,'Za päť rovnakých kníh zaplatíš 42,50 €. Koľko stojí osem takých kníh v eurách?', '68',['65','72','76'],'Jedna kniha stojí 42,50 : 5 = 8,50 €. Osem kníh stojí 8 × 8,50 = 68 €.', '42.5/5*8')

# Grade 9: powers and roots, linear reasoning, Pythagoras and solids,
# statistical investigations and practical multistep problems.
q(9,0,'Urči nezápornú druhú odmocninu z čísla 225.', '15',['25','14','112,5'],'Hľadáme nezáporné číslo, ktorého druhá mocnina je 225. Platí 15 × 15 = 225, teda √225 = 15.', '225**0.5')
q(9,0,'Vypočítaj 2⁵ × 2³.', '256',['64','128','1024'],'Pri násobení mocnín s rovnakým základom sčítame exponenty: 2⁵ × 2³ = 2⁸ = 256.', '2**5*2**3')
q(9,0,'Akú desatinnú hodnotu má 10⁻³?', '0,001',['0,003','−1000','0,01'],'Záporný exponent znamená prevrátenú hodnotu: 10⁻³ = 1/10³ = 1/1000 = 0,001.', '10**(-3)')
q(9,0,'Vypočítaj (3 × 10⁴) × (2 × 10³).', '60000000',['6000000','600000000','50000000'],'Násobíme koeficienty 3 × 2 = 6 a mocniny 10⁴ × 10³ = 10⁷. Výsledok je 6 × 10⁷ = 60 000 000.', '(3*10**4)*(2*10**3)')
q(9,0,'Vypočítaj √(81 + 144).', '15',['21','225','12'],'Najprv spočítame pod odmocninou: 81 + 144 = 225. Až potom odmocníme: √225 = 15.', '(81+144)**0.5')
q(9,0,'Vypočítaj (3/2)² − 1/4.', '2',['1','5/2','1/2'],'Druhá mocnina zlomku je 9/4. Odčítame 1/4 a dostaneme 8/4 = 2.', '(3/2)**2-1/4')

q(9,1,'Cena 80 mincí sa zvýši o 25 % a následne zníži o 20 % z novej ceny. Aká je konečná cena?', '80',['84','76','100'],'Po zdražení je 80 × 1,25 = 100 mincí. Po zlacnení o 20 % je 100 × 0,8 = 80 mincí.', '80*1.25*0.8')
q(9,1,'Dĺžky podobných útvarov sa zväčšia v pomere 3 : 2. Akým číslom sa násobí ich obsah?', '9/4',['3/2','2/3','3'],'Obsah sa mení s druhou mocninou koeficientu podobnosti. Platí (3/2)² = 9/4.', '(3/2)**2')
q(9,1,'Nepriama úmernosť má predpis y = 48/x. Aké je y pre x = 6?', '8',['42','288','6'],'Do predpisu dosadíme x = 6: y = 48 : 6 = 8. Súčin x × y je stále 48.', '48/6')
q(9,1,'Vklad 1 200 € má jednoduchý úrok 4 % ročne. Aký je úrok za dva roky bez úročenia úrokov?', '96',['48','99,84','192'],'Ročný úrok je 1 200 × 0,04 = 48 €. Pri jednoduchom úročení za dva roky získame 2 × 48 = 96 €.', '1200*4/100*2')
q(9,1,'Po zľave 30 % stojí výbava 84 €. Aká bola pôvodná cena v eurách?', '120',['109,2','114','100'],'Po zľave zostáva 70 % pôvodnej ceny. Hľadáme základ: 84 : 0,70 = 120 €.', '84/(1-30/100)')
q(9,1,'Stĺpik vysoký 1,8 m vrhá tieň 2,4 m. Strom v rovnakom čase vrhá tieň 12 m. Aká je výška stromu v metroch?', '9',['16','10,2','6'],'Trojuholníky výšky a tieňa sú podobné. Výška stromu je 12 × 1,8 : 2,4 = 9 m.', '12*1.8/2.4')

q(9,2,'Vyrieš rovnicu 2(3x − 2) = 20.', '4',['3','6','8'],'Roznásobíme: 6x − 4 = 20. Pripočítame 4 a delíme 6: x = 24/6 = 4. Skúška: 2(12 − 2) = 20.', '(20+4)/6')
q(9,2,'Vyrieš rovnicu 5x − 7 = 2x + 11.', '6',['4','18','−6'],'Odčítame 2x a pripočítame 7: 3x = 18. Vydelíme tromi, teda x = 6. Obe strany potom majú hodnotu 23.', '(11+7)/(5-2)')
q(9,2,'Vyrieš rovnicu x/3 + 2 = 7.', '15',['3','9','27'],'Najprv odčítame 2: x/3 = 5. Potom obe strany násobíme tromi: x = 15.', '(7-2)*3')
q(9,2,'Ktorý zápis vystihuje všetky riešenia nerovnice 3x − 2 < 10?', 'x < 4',['x > 4','x < 12','x = 4'],'Pripočítame 2: 3x < 12. Delíme kladným číslom 3, preto sa znak nemení: x < 4.')
q(9,2,'Dva vedľajšie uhly majú veľkosti (2x + 15)° a (3x − 10)°. Urči x.', '35',['36','31','37'],'Vedľajšie uhly majú súčet 180°. Preto 2x + 15 + 3x − 10 = 180, čiže 5x + 5 = 180 a x = 35.', '(180-15+10)/(2+3)')
q(9,2,'Akú hodnotu má y = −2x + 5 pre x = −3?', '11',['−1','1','−11'],'Dosadíme záporné číslo aj so zátvorkou: y = −2 × (−3) + 5 = 6 + 5 = 11.', '-2*(-3)+5')

q(9,3,'Pravouhlý trojuholník má odvesny 3 cm a 4 cm. Aká je prepona v centimetroch?', '5',['7','1','25'],'Pytagorova veta dáva c² = 3² + 4² = 9 + 16 = 25. Kladná dĺžka c je √25 = 5 cm.', '(3**2+4**2)**0.5')
q(9,3,'Rebrík dlhý 13 m siaha na stene do výšky 12 m. Koľko metrov je jeho päta od steny na rovnej zemi?', '5',['1','7','25'],'Rebrík je prepona. Vzdialenosť od steny a spĺňa a² = 13² − 12² = 169 − 144 = 25, teda a = 5 m.', '(13**2-12**2)**0.5')
q(9,3,'Obdĺžnik má uhlopriečku 10 cm a jednu stranu 6 cm. Aká je druhá strana v centimetroch?', '8',['4','16','64'],'Uhlopriečka tvorí preponu pravouhlého trojuholníka. Druhá strana je √(10² − 6²) = √64 = 8 cm.', '(10**2-6**2)**0.5')
q(9,3,'Valec má polomer 3 dm a výšku 10 dm. Použi π = 3,14. Aký je objem v dm³?', '282,6',['94,2','188,4','28,26'],'Objem valca je V = πr²v. Dosadíme 3,14 × 3² × 10 = 282,6 dm³.', '3.14*3*3*10')
q(9,3,'Kužeľ má obsah podstavy 12 cm² a výšku 9 cm. Aký je jeho objem v cm³?', '36',['108','54','27'],'Objem kužeľa je tretina súčinu obsahu podstavy a výšky: V = 12 × 9 : 3 = 36 cm³.', '12*9/3')
q(9,3,'Guľa má polomer 3 cm. Použi π = 3,14. Aký je jej objem v cm³?', '113,04',['37,68','84,78','339,12'],'Vzorec je V = 4πr³/3. Dosadíme 4 × 3,14 × 27 : 3 = 113,04 cm³.', '4*3.14*3**3/3')

q(9,4,'Priemer štyroch výsledkov 6, 8, x a 10 je 9. Urči x.', '12',['9','10','14'],'Súčet štyroch čísel musí byť 4 × 9 = 36. Známe hodnoty majú súčet 24, preto x = 36 − 24 = 12.', '4*9-6-8-10')
q(9,4,'Usporiadané výsledky sú 3, 8, 8, 12, 14. Ktorá je prostredná hodnota, teda medián?', '8',['9','12','3'],'Pri piatich usporiadaných hodnotách je medián tretí prvok. V tomto súbore je to číslo 8.')
q(9,4,'Hodíme dvoma nezávislými spravodlivými kockami. Aká je pravdepodobnosť súčtu 7?', '1/6',['1/12','1/7','1/3'],'Spolu je 6 × 6 = 36 usporiadaných možností. Súčet 7 tvoria dvojice (1,6), (2,5), (3,4), (4,3), (5,2), (6,1), teda 6/36 = 1/6.', '6/36')
q(9,4,'Tabuľka závislosti obsahuje dvojice (1; 4), (2; 8), (3; 12). Aká je hodnota y/x v každom riadku?', '4',['3','8','12'],'Vypočítame 4/1 = 4, 8/2 = 4 a 12/3 = 4. Stály podiel je 4 a ide o priamu úmernosť y = 4x.', '12/3')
q(9,4,'Z 60 žiakov vybralo možnosť A presne 18. Aká je relatívna početnosť možnosti A v percentách?', '30',['18','42','60'],'Relatívna početnosť je 18/60 = 0,3. Po vynásobení 100 dostaneme 30 %.', '18/60*100')
q(9,4,'Bod leží na grafe y = 2x + 1 a má súradnicu x = 3. Aká je jeho súradnica y?', '7',['6','5','4'],'Do predpisu grafu dosadíme x = 3: y = 2 × 3 + 1 = 7. Bod má súradnice (3; 7).', '2*3+1')

q(9,5,'Mesačný poplatok je 36 € a každá jazda stojí 1,50 €. Koľko jázd si využil, ak účet je 81 €?', '30',['54','45','20'],'Od účtu odčítame pevný poplatok: 81 − 36 = 45 €. Počet jázd je 45 : 1,50 = 30.', '(81-36)/1.5')
q(9,5,'Obdĺžnikový dvor má rozmery 12 m a 9 m. Koľko metrov meria jeho uhlopriečka?', '15',['21','108','3'],'Uhlopriečka je prepona: d = √(12² + 9²) = √(144 + 81) = √225 = 15 m.', '(12**2+9**2)**0.5')
q(9,5,'Prvé krmivo stojí 4 € za 3 kg a druhé 5 € za 2 kg. Aká je cena prvého krmiva za 6 kg v eurách?', '8',['12','15','9'],'Šesť kilogramov sú dve trojkilogramové balenia. Cena je 2 × 4 = 8 €; druhé krmivo by stálo 3 × 5 = 15 €.', '6/3*4')
q(9,5,'Valcová nádrž má polomer 2 dm a výšku 5 dm. Použi π = 3,14. Koľko litrov vody sa do nej zmestí?', '62,8',['31,4','125,6','6,28'],'V = πr²v = 3,14 × 4 × 5 = 62,8 dm³. Keďže 1 dm³ = 1 liter, objem je 62,8 litra.', '3.14*2*2*5')
q(9,5,'Z ceny 100 € najprv odpočítajú 15 % a potom kupón 5 €. Koľko eur zaplatíš?', '80',['85','95','75'],'Percentuálna zľava je 15 €. Po nej cena klesne na 85 € a kupón ju zníži na 85 − 5 = 80 €.', '100*(1-15/100)-5')
q(9,5,'Jeden kohútik naplní nádrž za 6 hodín, druhý za 3 hodiny. Za koľko hodín ju naplnia spolu pri stálom prietoku?', '2',['9','4,5','3'],'Za hodinu naplnia 1/6 + 1/3 = 1/2 nádrže. Celú nádrž preto naplnia za 1 : (1/2) = 2 hodiny.', '1/(1/6+1/3)')

# Numerion expansion: append two multistep tasks to each grade/topic. Existing
# 01..06 IDs, prompts, options, answer positions and explanations stay untouched.
q(7,0,'Zo 48 kryštálov použiješ najprv 3/8. Potom použiješ 1/5 zo zvyšných kryštálov. Koľko kryštálov ti zostane?', '24',['18','30','12'],'Najprv použiješ 48 × 3/8 = 18 kryštálov, takže zostane 30. Z nich použiješ 30 × 1/5 = 6. Nakoniec zostane 30 − 6 = 24 kryštálov.', '(48-48*3/8)*(1-1/5)')
q(7,0,'V nádobe je 1 a 1/2 litra vody. Odoberieš 2/5 litra vody a pridáš 3/4 litra vody. Potom odleješ 2/3 vody z nádoby. Koľko litrov vody zostane?', '37/60',['37/30','17/60','3/5'],'Najprv počítame 3/2 − 2/5 + 3/4 = 30/20 − 8/20 + 15/20 = 37/20 litra. Po odliatí 2/3 zostáva 1/3 vody. Preto zostane 37/20 × 1/3 = 37/60 litra.', '(3/2-2/5+3/4)*(1-2/3)')
q(7,1,'Chodník na mape s mierkou 1 : 20 000 meria 3 cm. Spiatočná cesta je o 25 % dlhšia než tento chodník v skutočnosti. Koľko metrov meria spiatočná cesta?', '750',['625','450','1500'],'Chodník meria v skutočnosti 3 × 20 000 = 60 000 cm = 600 m. Štvrtina zo 600 je 150. Spiatočná cesta je dlhšia o 150 m, teda meria 600 + 150 = 750 m.', '3*20000/100*(1+25/100)')
q(7,1,'Batoh po zľave 20 % stojí 72 €. Prilba stojí jednu tretinu pôvodnej ceny batoha. Koľko eur stojí prilba?', '30',['24','18','36'],'Cena 72 € predstavuje 80 % pôvodnej ceny batoha. Pôvodná cena je 72 : 0,8 = 90 €. Prilba stojí tretinu z 90 €, teda 90 : 3 = 30 €.', '72/(1-20/100)/3')
q(7,2,'Neznáme číslo zväčšíš o 4, výsledok vydelíš tromi a potom pripočítaš 2. Dostaneš 9. Aké bolo neznáme číslo?', '17',['11','21','25'],'Postupujeme odzadu: 9 − 2 = 7, potom 7 × 3 = 21 a nakoniec 21 − 4 = 17. Skúška je (17 + 4) : 3 + 2 = 7 + 2 = 9.', '(9-2)*3-4')
q(7,2,'Za štyri rovnaké balíčky a jednu tubu za 7 € zaplatíš spolu 39 €. Koľko eur stojí šesť takých balíčkov bez tuby?', '48',['39','42','56'],'Od celkovej ceny odčítame tubu: 39 − 7 = 32 €. Jeden balíček stojí 32 : 4 = 8 €. Šesť balíčkov preto stojí 6 × 8 = 48 €.', '(39-7)/4*6')
q(7,3,'Akvárium má vnútorné rozmery 60 cm, 40 cm a 30 cm. Naplníš ho do 3/4 jeho objemu. Koľko litrov vody je v akváriu?', '54',['72','18','540'],'Celý objem je 60 × 40 × 30 = 72 000 cm³. Tri štvrtiny sú 54 000 cm³. Keďže jeden liter má 1 000 cm³, v akváriu je 54 000 : 1 000 = 54 litrov.', '60*40*30*3/4/1000')
q(7,3,'Dvor má tvar obdĺžnika 14 m × 10 m. Celý záhon s rozmermi 8 m × 6 m leží vnútri dvora a nedláždi sa. Koľko štvorcových dlaždíc s hranou 0,5 m treba na zvyšok, ak nevzniká odpad?', '368',['92','184','560'],'Dvor má obsah 140 m² a záhon 48 m², takže sa dláždi 92 m². Jedna dlaždica má obsah 0,5 × 0,5 = 0,25 m². Počet dlaždíc je 92 : 0,25 = 368.', '(14*10-8*6)/(0.5*0.5)')
q(7,4,'Máš tri rôzne tričká, dvoje rôzne nohavice a dve rôzne čiapky. Dve tričká možno kombinovať s oboma nohavicami, tretie iba s jednými. Ku každej dovolenej dvojici vyberieš jednu čiapku. Koľko rôznych súprav vytvoríš?', '10',['8','12','6'],'Prvé dve tričká dávajú 2 × 2 = 4 dvojice s nohavicami. Tretie tričko pridá jednu dvojicu, spolu ich je 5. Každá má dve možnosti čiapky, preto existuje 5 × 2 = 10 súprav.', '(2*2+1)*2')
q(7,4,'Zo štyroch detí vyberáš kapitána a jeho zástupcu. Mila nemôže byť kapitánkou, ale zástupkyňou byť môže. Jedno dieťa nemôže mať obe úlohy. Koľko rôznych rozdelení úloh existuje?', '9',['6','12','8'],'Kapitána vyberieme z troch detí, pretože Mila túto úlohu mať nemôže. Pre každého kapitána zostanú tri možnosti zástupcu vrátane Mily. Dostaneme 3 × 3 = 9 rozdelení; na funkciách záleží.', '(4-1)*(4-1)')
q(7,5,'Trasa má 32 km. Ráno prejdeš 3/8 celej trasy a popoludní 1/4 celej trasy. Zvyšok ideš autobusom za 0,40 € za kilometer plus pevný poplatok 1,20 €. Koľko eur zaplatíš?', '6',['4,8','9,2','14'],'Pešo prejdeš 32 × 3/8 = 12 km a 32 × 1/4 = 8 km, spolu 20 km. Autobusu zostane 12 km. Cena je 12 × 0,40 + 1,20 = 4,80 + 1,20 = 6 €.', '(32-32*3/8-32*1/4)*0.4+1.2')
q(7,5,'Každý z 24 žiakov dostane 0,5 litra džúsu. Džús sa predáva iba v 1,5-litrových fľašiach po 2,40 €. Koľko eur sa vráti z 20 €, ak kúpiš presne potrebný počet fliaš?', '0,80',['1,20','2,40','8'],'Treba 24 × 0,5 = 12 litrov džúsu, čiže 12 : 1,5 = 8 fliaš. Cena je 8 × 2,40 = 19,20 €. Z dvadsiatich eur sa vráti 20 − 19,20 = 0,80 €.', '20-24*0.5/1.5*2.4')

q(8,0,'Vypočítaj −2,5 + 3/4 × 8 − (−1,5).', '5',['2','−5','3,5'],'Najprv násobíme: 3/4 × 8 = 6. Odčítanie záporného čísla znamená pripočítať 1,5. Dostaneme −2,5 + 6 + 1,5 = 5.', '-2.5+3/4*8-(-1.5)')
q(8,0,'Vypočítaj (−3/4 + 1/2) : (−5/6) − 1/5.', '1/10',['−1/2','−1/10','1/2'],'V zátvorke je −3/4 + 2/4 = −1/4. Delíme záporným zlomkom: (−1/4) × (−6/5) = 3/10. Odčítame 1/5 = 2/10 a získame 1/10.', '(-3/4+1/2)/(-5/6)-1/5')
q(8,1,'Tovar stojí 200 €. Najprv dostaneš zľavu 15 % a potom ďalšiu zľavu 10 % z už zníženej ceny. Nakoniec pripočítajú dopravu 5 €. Koľko eur zaplatíš?', '158',['155','165','153'],'Po prvej zľave je cena 200 × 0,85 = 170 €. Druhá zľava sa počíta zo 170 €, takže cena klesne na 170 × 0,9 = 153 €. S dopravou zaplatíš 153 + 5 = 158 €.', '200*(1-15/100)*(1-10/100)+5')
q(8,1,'Päť rovnako výkonných pracovníkov dokončí prácu za 12 dní pri 8 hodinách denne. Za koľko dní ju dokončí osem pracovníkov pri 6 hodinách denne, ak sa výkon každého nemení?', '10',['8','12','15'],'Celá práca potrebuje 5 × 12 × 8 = 480 pracovných hodín jedného človeka. Nová skupina urobí denne 8 × 6 = 48 takých hodín. Práca potrvá 480 : 48 = 10 dní.', '5*12*8/(8*6)')
q(8,2,'Rieš rovnicu 3(2x − 1) − 2(x + 4) = 17. Aké je x?', '7',['5','8','4'],'Roznásobíme zátvorky: 6x − 3 − 2x − 8 = 17. Spojíme členy na 4x − 11 = 17, preto 4x = 28. Po vydelení štyrmi dostaneme x = 7.', '(17+3+8)/(6-2)')
q(8,2,'Obdĺžnik má obvod 50 cm. Dlhšia strana je o 1 cm väčšia než trojnásobok kratšej. Aký je jeho obsah v cm²?', '114',['120','150','108'],'Kratšiu stranu označíme x a dlhšiu 3x + 1. Z obvodu dostaneme 2(x + 3x + 1) = 50, teda 8x = 48 a x = 6 cm. Dlhšia strana má 19 cm, preto obsah je 6 × 19 = 114 cm².', '((50/2-1)/4)*(3*((50/2-1)/4)+1)')
q(8,3,'Lichobežníkový dvor má základne 8 m a 14 m a výšku 5 m. Vydláždi sa 60 % jeho obsahu za 12 € za m². Koľko eur stojí dláždenie?', '396',['660','330','792'],'Obsah lichobežníka je (8 + 14) × 5 : 2 = 55 m². Dláždi sa 55 × 0,6 = 33 m². Cena je 33 × 12 = 396 €.', '(8+14)*5/2*60/100*12')
q(8,3,'Hranol má trojuholníkovú podstavu so základňou 6 cm a príslušnou výškou 4 cm. Výška hranola je 15 cm. Odoberie sa z neho 30 cm³ materiálu. Aký objem v cm³ zostane?', '150',['180','330','90'],'Obsah podstavy je 6 × 4 : 2 = 12 cm². Objem celého hranola je 12 × 15 = 180 cm³. Po odobratí materiálu zostáva 180 − 30 = 150 cm³.', '6*4/2*15-30')
q(8,4,'Aritmetický priemer štyroch meraní je 12. Po pridaní piateho merania je priemer všetkých piatich 13. Aká je hodnota piateho merania?', '17',['13','14','16'],'Prvé štyri merania majú súčet 4 × 12 = 48. Päť meraní musí mať súčet 5 × 13 = 65. Piate meranie preto má hodnotu 65 − 48 = 17.', '5*13-4*12')
q(8,4,'Vo vrecku sú tri modré a dve červené guľôčky. Náhodne vytiahneš postupne dve bez vrátenia, vždy s rovnakou šancou pre každú zostávajúcu guľôčku. Aká je pravdepodobnosť, že obe budú modré?', '3/10',['9/25','2/5','1/5'],'Všetkých usporiadaných dvojíc je 5 × 4 = 20, pretože prvú guľôčku nevraciame. Modré dvojice môžeme vytvoriť 3 × 2 = 6 spôsobmi. Pravdepodobnosť je 6/20 = 3/10.', '3*2/(5*4)')
q(8,5,'Izba má rozmery 5 m × 4 m. K jej obsahu pripočítaš 10 % podlahy ako rezervu. Jedno celé balenie pokryje 2 m² a stojí 18 €. Doprava stojí 15 €. Koľko eur zaplatíš?', '213',['198','195','231'],'Izba má 20 m², s desaťpercentnou rezervou treba 22 m². To je 22 : 2 = 11 celých balení. Podlaha stojí 11 × 18 = 198 € a s dopravou 198 + 15 = 213 €.', '(5*4)*(1+10/100)/2*18+15')
q(8,5,'Autobus ide 54 km rýchlosťou 72 km/h. Potom prejdeš pešo 1,8 km rýchlosťou 4,5 km/h. Koľko minút trvá celá cesta bez čakania a prestávok?', '69',['60','84','93'],'Autobus ide 54 : 72 = 0,75 hodiny, teda 45 minút. Peší úsek trvá 1,8 : 4,5 = 0,4 hodiny, teda 24 minút. Spolu je to 45 + 24 = 69 minút.', '(54/72+1.8/4.5)*60')

q(9,0,'Vypočítaj (√196 − 2³)² + 3².', '45',['15','27','117'],'Odmocnina zo 196 je 14 a 2³ = 8. V zátvorke zostane 6, jeho druhá mocnina je 36. Pripočítame 3² = 9, takže výsledok je 36 + 9 = 45.', '(196**0.5-2**3)**2+3**2')
q(9,0,'Vypočítaj (6 × 10⁵) : (3 × 10⁻²) − 5 × 10⁶.', '15000000',['1500000','19500000','25000000'],'Podiel koeficientov je 2 a exponent pri desiatke je 5 − (−2) = 7. Podiel je teda 2 × 10⁷ = 20 000 000. Po odčítaní 5 000 000 dostaneme 15 000 000.', '(6*10**5)/(3*10**(-2))-5*10**6')
q(9,1,'Po zľave 10 % a následnej ďalšej zľave 20 % z už zníženej ceny stojí bunda 72 €. Aká bola jej pôvodná cena v eurách?', '100',['90','96','104'],'Po oboch zľavách zostáva 0,9 × 0,8 = 0,72 pôvodnej ceny, čiže 72 %. Pôvodná cena je 72 : 0,72 = 100 €. Skúška: 100 × 0,9 × 0,8 = 72 €.', '72/((1-10/100)*(1-20/100))')
q(9,1,'Model nádoby má všetky dĺžkové rozmery 50-krát menšie než skutočná nádoba s objemom 4 m³. Aký objem má model v cm³?', '32',['80000','1600','8'],'Objem sa zmenší 50³ = 125 000-krát. Skutočná nádoba má objem 4 000 000 cm³, pretože 1 m³ = 1 000 000 cm³. Model má objem 4 000 000 : 125 000 = 32 cm³.', '4*1000000/50**3')
q(9,2,'Rieš rovnicu (x − 2)/3 + (x + 1)/2 = 7. Aké je x?', '8,6',['8,2','7','9'],'Obe strany vynásobíme šiestimi: 2(x − 2) + 3(x + 1) = 42. Po úprave je 5x − 1 = 42, teda 5x = 43. Výsledok je x = 43/5 = 8,6.', '(7*6+4-3)/(2+3)')
q(9,2,'Súčet dvoch čísel je 52. Ak väčšie číslo zmenšíme o 4, dostaneme trojnásobok menšieho. Urči väčšie číslo.', '40',['36','39','44'],'Menšie číslo označíme x a väčšie je 52 − x. Platí 52 − x − 4 = 3x, teda 48 = 4x a x = 12. Väčšie číslo je 52 − 12 = 40; kontrola: 40 − 4 = 3 × 12.', '52-(52-4)/(1+3)')
q(9,3,'Pravouhlý trojuholník má odvesny 9 cm a 12 cm. Aký je jeho obvod v centimetroch?', '36',['30','42','108'],'Najprv určíme preponu: c = √(9² + 12²) = √225 = 15 cm. Obvod je súčet všetkých troch strán: 9 + 12 + 15 = 36 cm.', '9+12+(9**2+12**2)**0.5')
q(9,3,'Valcová nádoba s polomerom 3 cm a výškou 12 cm je naplnená vodou do 2/3 výšky. Koľko plných kužeľových nádob s rovnakým polomerom a výškou 6 cm možno touto vodou naplniť bez strát?', '4',['2','3','6'],'Výška vody vo valci je 12 × 2/3 = 8 cm, jej objem je π × 3² × 8 = 72π cm³. Jeden kužeľ má objem π × 3² × 6 : 3 = 18π cm³. Podiel 72π : 18π = 4, takže naplníme štyri nádoby.', '(3**2*12*2/3)/(3**2*6/3)')
q(9,4,'Dvanásť žiakov má priemerný výsledok 7,5 bodu a ďalších osem žiakov má priemer 9 bodov. Aký je priemerný počet bodov celej dvadsaťčlennej skupiny?', '8,1',['8,25','8,4','8'],'Prvá skupina získala spolu 12 × 7,5 = 90 bodov a druhá 8 × 9 = 72 bodov. Celkový súčet 162 delíme všetkými 20 žiakmi: 162 : 20 = 8,1 bodu. Priemery skupín nemožno iba sčítať a deliť dvomi.', '(12*7.5+8*9)/(12+8)')
q(9,4,'Hodíš dvoma nezávislými spravodlivými šesťstennými kockami. Aká je pravdepodobnosť, že aspoň na jednej padne šestka?', '11/36',['1/3','1/6','25/36'],'Spolu je 6 × 6 = 36 rovnako pravdepodobných usporiadaných výsledkov. Bez šestky je ich 5 × 5 = 25. Aspoň jednu šestku má preto 36 − 25 = 11 výsledkov, teda pravdepodobnosť je 11/36.', '(6*6-5*5)/(6*6)')
q(9,5,'Požičovňa A účtuje 6 € plus 2 € za hodinu. Požičovňa B účtuje iba 3,50 € za hodinu. Na koľko celých hodín si požičiaš bicykel, aby bola A presne o 3 € lacnejšia než B?', '6',['4','5','8'],'Cenu A zapíšeme 6 + 2h a cenu B ako 3,5h. Rozdiel B − A má byť 3 €, takže 3,5h − (6 + 2h) = 3. Dostaneme 1,5h = 9 a h = 6. Skúška: A stojí 18 € a B 21 €.', '(3+6)/(3.5-2)')
q(9,5,'Otvorená nádrž má vnútornú dĺžku 4 m, šírku 3 m a hĺbku 2 m. Zvnútra sa natiera dno a všetky štyri steny dvoma vrstvami. Jedna vrstva spotrebuje 0,25 litra na m² a liter náteru stojí 10 €. Koľko eur stojí potrebný náter bez odpadu?', '200',['120','240','400'],'Dno má 4 × 3 = 12 m² a steny spolu 2 × 4 × 2 + 2 × 3 × 2 = 28 m², celkom 40 m². Dve vrstvy spotrebujú 40 × 2 × 0,25 = 20 litrov. Náter preto stojí 20 × 10 = 200 €.', '(4*3+2*4*2+2*3*2)*2*0.25*10')

QUESTION_COUNT_BEFORE_EXPANSION = len(ROWS)

# Extra practice for the two textbook chapters in each grade and strand.
# Questions 09 and 10 accompany the first chapter, 11 and 12 the second.
# Grade 7
q(7,0,'O koľko je zlomok 5/6 väčší než zlomok 7/12?', '1/4',['1/12','1/3','3/4'],'Prepíš 5/6 na 10/12. Rozdiel je 10/12 − 7/12 = 3/12, teda 1/4.', '5/6-7/12')
q(7,0,'Zapíš 1,45 kg ako zlomok kilogramu v základnom tvare.', '29/20',['9/20','14/5','29/10'],'Číslo 1,45 zapíš ako 145/100. Čitateľ aj menovateľ vydel piatimi a dostaneš 29/20 kg.', '145/100')
q(7,0,'Z 80 korálikov minieš na náramky 1/5. Z toho, čo zostane, použiješ 3/8 na prívesky. Koľko korálikov ešte máš?', '40',['34','24','64'],'Po náramkoch zostane 80 − 16 = 64 korálikov. Na prívesky minieš 3/8 zo 64, teda 24. Ostane 64 − 24 = 40.', '80*(1-1/5)*(1-3/8)')
q(7,0,'Obsluha predá ráno 3/8 vstupeniek a popoludní 1/5 zo zvyšku. Na konci má 48 vstupeniek. Koľko ich mala na začiatku?', '96',['60','72','80'],'Štyridsaťosem lístkov tvorí 4/5 zo zvyšku po rannom predaji. Po rannom predaji teda bolo 48 × 5/4 = 60 lístkov. To je 5/8 celku, preto na začiatku bolo 60 × 8/5 = 96 lístkov.', '48/(1-1/5)/(1-3/8)')

q(7,1,'Ema získala 42 bodov zo 60 možných. Koľko percent bodov získala?', '70',['42','60','72'],'Získaný podiel je 42 : 60 = 0,7. Násobíme stovkou a dostaneme 70 %.', '42/60*100')
q(7,1,'Skutočný chodník meria 900 m. Koľko centimetrov meria na mape s mierkou 1 : 15 000?', '6',['0,6','60','13,5'],'Dĺžku premeň na 90 000 cm. Jeden centimeter na mape predstavuje 15 000 cm v teréne. Na mape je preto 90 000 : 15 000 = 6 cm.', '900*100/15000')
q(7,1,'V zásielke 1 500 dielov tvoria vyradené kusy 6 ‰. Koľko dielov vyradili?', '9',['6','90','15'],'Promile je tisícina. Šesť promile z 1 500 je 1 500 × 6/1 000 = 9 dielov.', '1500*6/1000')
q(7,1,'Bunda stojí po zľave 15 % presne 68 €. Koľko eur stála pred zľavou?', '80',['78,20','57,80','83'],'Cena po zľave tvorí 85 % pôvodnej ceny. Pôvodnú cenu získaš delením 68 : 0,85 = 80 €. Zľava z 80 € je 12 €, takže po jej odčítaní vyjde 68 €.', '68/(1-15/100)')

q(7,2,'Vypočítaj 35 − 24 : 6 × 3.', '23',['33,5','13','19'],'Delenie a násobenie počítaj zľava doprava. Najprv 24 : 6 = 4, potom 4 × 3 = 12. Teraz odčítaj 35 − 12 = 23.', '35-24/6*3')
q(7,2,'Kupujúci zaplatil 51 mincí za päť rovnakých štítov a dopravu za 6 mincí. Koľko stojí jeden štít?', '9',['10,2','11,4','45'],'Doprava sa platí raz. Za štíty spolu zaplatil 51 − 6 = 45 mincí. Cena jedného je 45 : 5 = 9 mincí.', '(51-6)/5')
q(7,2,'Vypočítaj 54 : (12 − 3) + 4 × 2.', '14',['20','12','18'],'Začni zátvorkou, 12 − 3 = 9. Potom 54 : 9 = 6 a 4 × 2 = 8. Výsledok je 6 + 8 = 14.', '54/(12-3)+4*2')
q(7,2,'Od čísla odčítam 3, výsledok vynásobím 4 a potom vydelím 7. Vyjde 12. Aké bolo pôvodné číslo?', '24',['21','15','84'],'Postupuj odzadu. Vynásob 12 × 7 = 84, potom vydeľ 84 : 4 = 21 a pripočítaj 3. Po dosadení vyjde (24 − 3) × 4 : 7 = 12.', '12*7/4+3')

q(7,3,'Kocka má povrch 150 cm². Koľko centimetrov meria jej hrana?', '5',['6','15','25'],'Šesť rovnakých stien má po 150 : 6 = 25 cm². Štvorec s obsahom 25 cm² má stranu 5 cm, lebo 5 × 5 = 25.', '(150/6)**0.5')
q(7,3,'Nádoba v tvare kvádra má vnútorné rozmery 25 cm, 16 cm a 10 cm. Koľko mililitrov sa do nej zmestí?', '4000',['400','40','40000'],'Objem kvádra je 25 × 16 × 10 = 4 000 cm³. Jeden cm³ je jeden mililiter, preto sa zmestí 4 000 ml.', '25*16*10')
q(7,3,'Dvor meria 11 m × 8 m. Celý rybník s rozmermi 4 m × 3 m leží vnútri dvora. Koľko m² dvora zostáva mimo rybníka?', '76',['88','12','52'],'Obsah dvora je 11 × 8 = 88 m². Rybník zaberá 4 × 3 = 12 m². Zostáva 88 − 12 = 76 m².', '11*8-4*3')
q(7,3,'Z plochy 8 m × 6 m sa nedláždi záhon 4 m × 2 m. Dlaždica má rozmery 0,5 m × 0,4 m. Koľko kusov kúpiš s presne 5 % rezervou, ak bez rezervy pokryješ plochu bez odpadu?', '210',['200','105','252'],'Plocha mimo záhona je 48 − 8 = 40 m². Jedna dlaždica pokryje 0,2 m², takže ich treba 200. Päť percent z 200 je 10 kusov. Spolu kúpiš 210 dlaždíc.', '(8*6-4*2)/(0.5*0.4)*(1+5/100)')

q(7,4,'Zástavu navrhneš zo štyroch farieb podkladu, troch znakov a dvoch okrajov. Z každej skupiny vyberieš jednu možnosť. Koľko zástav môže vzniknúť?', '24',['9','12','16'],'Každý zo štyroch podkladov môžeš skombinovať s tromi znakmi a dvoma okrajmi. Spolu je 4 × 3 × 2 = 24 zástav.', '4*3*2')
q(7,4,'Na výpravu vyberieš dve z piatich rôznych máp. Poradie výberu sa nerozlišuje. Koľko rôznych dvojíc môžeš vybrať?', '10',['20','25','5'],'Pri rozlíšení poradia máš 5 × 4 = 20 možností. Každá dvojica sa tak počíta dvakrát. Vydelením dvoma dostaneš 10 dvojíc.', '5*4/2')
q(7,4,'Dvojciferné číslo skladáš z číslic 0, 2, 4 a 6 bez opakovania. Koľko takých čísel existuje?', '9',['12','6','16'],'Cifra desiatok má tri možnosti, lebo nesmie byť nula. Cifra jednotiek má po vybratí desiatok tiež tri možnosti. Spolu 3 × 3 = 9.', '(4-1)*(4-1)')
q(7,4,'V lese sú dve severné a tri južné trasy. Na konci každej severnej trasy si môžeš vybrať z dvoch rozhľadní a na konci každej južnej z troch. Koľko dvojíc trasa a cieľ môžeš naplánovať?', '13',['25','10','30'],'Strom možností rozdelíme podľa smeru. Sever má 2 × 2 = 4 možnosti a juh 3 × 3 = 9. Rozdielne vetvy sčítame a dostaneme 13.', '2*2+3*3')

q(7,5,'Na opravu mosta treba tri dosky dlhé 85 cm a dve dlhé 1,2 m. Koľko metrov dreva treba bez odpadu?', '4,95',['2,55','5,19','495'],'Premeň 85 cm na 0,85 m. Kratšie dosky spolu merajú 3 × 0,85 = 2,55 m, dlhšie 2 × 1,2 = 2,4 m. Spolu je to 4,95 m.', '3*0.85+2*1.2')
q(7,5,'Máš 20 €. Kúpiš päť energetických tyčiniek po 1,35 € a dva obväzy po 2,10 €. Koľko eur ti zostane?', '9,05',['10,95','11,15','6,95'],'Za tyčinky zaplatíš 6,75 € a za obväzy 4,20 €. Spočítaj výdavky na 10,95 €. Z dvadsiatich eur zostane 9,05 €.', '20-(5*1.35+2*2.1)')
q(7,5,'Každý z ôsmich členov výpravy potrebuje 750 ml vody. Koľko 1,5-litrových fliaš naplníš, aby si mal presne dosť vody?', '4',['6','8','12'],'Premeň 750 ml na 0,75 l. Osem ľudí potrebuje 8 × 0,75 = 6 litrov. Vydelením 6 : 1,5 dostaneš 4 fľaše.', '8*0.75/1.5')
q(7,5,'Na trase prejdeš 2,4 km za prvých 30 minút. Celá trasa meria 6 km. Koľko minút od štartu uplynie do cieľa, ak tempo zachováš a oddýchneš si 10 minút?', '85',['75','46','100'],'Za minútu prejdeš 2,4 : 30 = 0,08 km. Na celých 6 km potrebuješ 6 : 0,08 = 75 minút chôdze. S prestávkou je to 85 minút.', '6/(2.4/30)+10')

# Grade 8
q(8,0,'Vypočítaj (−3/4 − (−1/2)) × 8.', '−2',['−10','2','−1/4'],'Odčítanie záporného čísla je sčítanie jeho opačného čísla. V zátvorke vyjde −3/4 + 2/4 = −1/4. Po vynásobení ôsmimi dostaneme −2.', '(-3/4-(-1/2))*8')
q(8,0,'Vypočítaj −2,4 : 0,6 + 1,5.', '−2,5',['5,5','−5,5','−1,5'],'Najprv vydelíme −2,4 : 0,6 = −4. K zápornému výsledku potom pripočítame 1,5 a dostaneme −2,5.', '-2.4/0.6+1.5')
q(8,0,'Snímač má odchýlku −4,8 °C. Kalibrácia pripočíta k odchýlke 1,3 °C. Aká je absolútna hodnota novej odchýlky v °C?', '3,5',['−3,5','6,1','1,3'],'Nová odchýlka je −4,8 + 1,3 = −3,5 °C. Absolútna hodnota je vzdialenosť čísla od nuly, teda 3,5 °C.', '-(-4.8+1.3)')
q(8,0,'Cieľová teplota je 12,5 °C. Tri merania sú 10,5 °C, 13,5 °C a 15,5 °C. Aký je súčet ich absolútnych odchýlok od cieľa v °C?', '6',['2','3','12'],'Odchýlky od cieľa sú −2, +1 a +3 °C. Ich absolútne hodnoty sú 2, 1 a 3 °C. Sčítame ich a dostaneme 6 °C.', '(12.5-10.5)+(13.5-12.5)+(15.5-12.5)')

q(8,1,'Výprava zvyčajne stojí 80 €. Cez víkend cena stúpne o 15 %. Koľko eur stojí cez víkend?', '92',['68','95','12'],'Príplatok je 0,15 × 80 = 12 €. Pripočítame ho k pôvodným 80 € a dostaneme 92 €.', '80*1.15')
q(8,1,'Členská karta po zľave 15 % stojí 102 €. Koľko eur stála pred zľavou?', '120',['117,3','86,7','153'],'Zaplatených 102 € predstavuje 85 % pôvodnej ceny. Celý základ zistíme delením 102 : 0,85 = 120 €.', '102/0.85')
q(8,1,'Graf priamej úmernosti prechádza bodom, v ktorom x = 4 a y = 10. Akú hodnotu má y pri x = 7?', '17,5',['13','22,5','2,5'],'Pri priamej úmernosti je podiel y : x stály. Z prvého bodu dostaneme 10 : 4 = 2,5. Pri x = 7 teda y = 2,5 × 7 = 17,5.', '10/4*7')
q(8,1,'Na grafe nepriamej úmernosti je bod s hodnotami x = 5 a y = 12. Akú hodnotu má y pri x = 8?', '7,5',['19,2','15','4,8'],'Pri nepriamej úmernosti je stály súčin x × y. Z prvého bodu máme 5 × 12 = 60. Hodnota pri x = 8 je 60 : 8 = 7,5.', '5*12/8')

q(8,2,'Vypočítaj hodnotu výrazu −3(2x − 1) + x + 5 pre x = −2.', '18',['22','−12','6'],'Po dosadení je v zátvorke 2 × (−2) − 1 = −5. Súčin (−3) × (−5) je 15. Potom 15 − 2 + 5 = 18.', '-3*(2*(-2)-1)+(-2)+5')
q(8,2,'Akú hodnotu má výraz 2a + 3(a − 2) − 4 pre a = 6?', '20',['24','26','30'],'Roznásobením zátvorky vznikne 2a + 3a − 6 − 4 = 5a − 10. Po dosadení a = 6 vyjde 30 − 10 = 20.', '2*6+3*(6-2)-4')
q(8,2,'Obdĺžniková tabuľa má obvod 42 cm. Jej dlhšia strana je o 3 cm dlhšia než kratšia. Aká dlhá je kratšia strana v centimetroch?', '9',['12','18','10,5'],'Súčet dĺžok dvoch rôznych strán je 42 : 2 = 21 cm. Ak je kratšia strana x, platí x + (x + 3) = 21. Potom 2x = 18 a x = 9 cm.', '(42/2-3)/2')
q(8,2,'Obdĺžniková mapa má obvod 62 cm. Jej dĺžka je o 2 cm menšia než dvojnásobok šírky. Aký je obsah mapy v cm²?', '220',['242','264','320'],'Polovica obvodu je 31 cm. Pre šírku x platí x + (2x − 2) = 31, teda 3x = 33 a x = 11 cm. Dĺžka je 20 cm. Obsah je 11 × 20 = 220 cm².', '((62/2+2)/3)*(2*((62/2+2)/3)-2)')

q(8,3,'Rovnobežník má obsah 72 cm² a zvolenú stranu dlhú 9 cm. Aká je výška na túto stranu v centimetroch?', '8',['16','9','63'],'Obsah rovnobežníka je súčin strany a výšky na túto stranu. Výšku zistíme ako 72 : 9 = 8 cm.', '72/9')
q(8,3,'Kruhová plošina má priemer 14 m. Aký má obsah v m²? Použi π = 3,14.', '153,86',['43,96','307,72','615,44'],'Polomer je polovica priemeru, teda 7 m. Obsah kruhu je π × r² = 3,14 × 7 × 7 = 153,86 m².', '3.14*(14/2)**2')
q(8,3,'Kolmý hranol je vysoký 10 cm. Podstavou je pravouhlý trojuholník so stranami 3 cm, 4 cm a 5 cm. Aký je povrch hranola v cm²?', '132',['120','126','60'],'Podstava má obsah 3 × 4 : 2 = 6 cm². Tri obdĺžniky plášťa majú spolu (3 + 4 + 5) × 10 = 120 cm². S dvoma podstavami je povrch 132 cm².', '2*(3*4/2)+(3+4+5)*10')
q(8,3,'Vyrábaš kvádrovú škatuľku bez veka, dlhú 5 cm, širokú 4 cm a vysokú 3 cm. Koľko cm² kartónu potrebuješ na dno a štyri steny? Záložky zanedbaj.', '74',['54','60','94'],'Dno má 5 × 4 = 20 cm². Dlhé steny majú spolu 2 × 5 × 3 = 30 cm² a krátke 2 × 4 × 3 = 24 cm². Spolu potrebuješ 74 cm².', '5*4+2*5*3+2*4*3')

q(8,4,'Prieskumník získal v piatich kolách 6, 9, 12, 7 a 11 bodov. Aký je jeho aritmetický priemer?', '9',['8','9,5','11'],'Najprv sčítame body: 6 + 9 + 12 + 7 + 11 = 45. Súčet vydelíme počtom kôl: 45 : 5 = 9 bodov.', '(6+9+12+7+11)/5')
q(8,4,'Roztočíš koleso rozdelené na desať rovnako veľkých polí. Tri sú zelené a dve modré. Aká je pravdepodobnosť, že ručička zastane na zelenom alebo modrom poli?', '1/2',['3/10','1/5','3/50'],'Jedno pole je zelené alebo modré, preto priaznivé možnosti spočítame. Je ich 3 + 2 = 5 z desiatich, teda 5/10 = 1/2.', '(3+2)/10')
q(8,4,'Z vrecka so štyrmi zelenými a dvoma fialovými guľôčkami náhodne vytiahneš dve po sebe bez vrátenia. Aká je pravdepodobnosť, že prvá bude zelená a druhá fialová?', '4/15',['2/9','8/15','1/3'],'Prvá guľôčka je zelená s pravdepodobnosťou 4/6. Potom zostane päť guľôčok, z nich dve fialové. Pre dané poradie preto násobíme 4/6 × 2/5 = 4/15.', '4/6*2/5')
q(8,4,'Z vrecka s piatimi bielymi a troma čiernymi guľôčkami náhodne vytiahneš dve po sebe bez vrátenia. Aká je pravdepodobnosť, že budú mať rôzne farby?', '15/28',['15/56','15/32','13/28'],'Rôzne farby vzniknú v poradí biela, čierna alebo čierna, biela. Pravdepodobnosti oboch poradí sčítame: 5/8 × 3/7 + 3/8 × 5/7 = 30/56 = 15/28.', '5/8*3/7+3/8*5/7')

q(8,5,'Dodávka ide rovnomerne 48 km/h. Koľko kilometrov prejde za 35 minút?', '28',['16,8','35','80'],'Čas 35 minút je 35/60 hodiny. Dráha je rýchlosť krát čas: 48 × 35/60 = 28 km.', '48*35/60')
q(8,5,'Do nádrže sa zmestí 0,32 m³ vody. Koľko 40-litrových nádob možno naplniť z plnej nádrže bez preliatia?', '8',['4','0,8','80'],'Jeden meter kubický je 1 000 litrov, teda 0,32 m³ = 320 l. Spolu naplníme 320 : 40 = 8 nádob.', '0.32*1000/40')
q(8,5,'Na výkrese v mierke 1 : 50 je lavica dlhá 3,6 cm. Koľko metrov meria v skutočnosti?', '1,8',['0,18','18','180'],'Skutočná dĺžka je 3,6 × 50 = 180 cm. Po prevode zo centimetrov na metre dostaneme 1,8 m.', '3.6*50/100')
q(8,5,'Obdĺžniková terasa meria na výkrese 4 cm × 3 cm. Mierka je 1 : 100. Jedno balenie dlažby pokryje 2,4 m². Koľko balení treba kúpiť, ak zanedbáme odpad?', '5',['4','6','50'],'Skutočné strany merajú 4 m a 3 m. Obsah terasy je 4 × 3 = 12 m². Na pokrytie celého obsahu potrebujeme 12 : 2,4 = 5 balení.', '(4*100/100)*(3*100/100)/2.4')

# Grade 9
q(9,0,'Vypočítaj (3³ − √81) : 3.', '6',['8','18','9'],'Najprv vypočítame 3³ = 27 a √81 = 9. Zátvorka dá 18. Potom 18 : 3 = 6.', '(3**3-81**0.5)/3')
q(9,0,'Urči hodnotu √(9/16) + (1/2)².', '1',['5/4','13/16','3/4'],'Odmocnina z 9/16 je 3/4, pretože (3/4)² = 9/16. Druhá mocnina 1/2 je 1/4. Ich súčet je 1.', '(9/16)**0.5+(1/2)**2')
q(9,0,'Sonda zaznamenala 4,7 × 10⁻⁴ metra. Akú desatinnú hodnotu namerala v metroch?', '0,00047',['0,0047','0,000047','47000'],'Exponent −4 znamená deliť číslom 10 000. Desatinná čiarka sa posunie o štyri miesta doľava, preto 4,7 : 10 000 = 0,00047 m.', '4.7*10**(-4)')
q(9,0,'Výprava spracuje za minútu 3,2 × 10⁴ záznamov. Za koľko minút spracuje 1,6 × 10⁶ záznamov pri stálom tempe?', '50',['5','500','20'],'Počet záznamov vydelíme množstvom za minútu. Platí 1,6 : 3,2 = 0,5 a 10⁶ : 10⁴ = 10². Výsledok je 0,5 × 100 = 50 minút.', '(1.6*10**6)/(3.2*10**4)')

q(9,1,'Cena výstroja je 160 €. Najprv stúpne o 15 %, potom klesne o 25 % z novej ceny. Koľko eur stojí nakoniec?', '138',['144','136','184'],'Po zvýšení je cena 160 × 1,15 = 184 €. Po zľave zostane 75 % z 184 €, čiže 184 × 0,75 = 138 €.', '160*1.15*0.75')
q(9,1,'Menší plán má dĺžky 3/4 dĺžok podobného väčšieho plánu. Menší má obsah 45 cm². Aký obsah v cm² má väčší?', '80',['60','75','90'],'Obsahy sa menia druhou mocninou pomeru dĺžok. Menší má 9/16 obsahu väčšieho, takže väčší má 45 : (9/16) = 80 cm².', '45/(3/4)**2')
q(9,1,'Model kocky má hranu 6 cm. Všetky rozmery zväčšíš v pomere 3 : 2. Aký objem v cm³ bude mať väčšia kocka?', '729',['324','486','972'],'Nová hrana je 6 × 3/2 = 9 cm. Objem kocky je tretia mocnina hrany. Teda 9³ = 729 cm³.', '(6*3/2)**3')
q(9,1,'Model nádrže má mierku 1 : 20 a objem 150 cm³. Aký objem má skutočná nádrž v litroch?', '1200',['3','60','120'],'Objem rastie s treťou mocninou mierky. Skutočný objem je 150 × 20³ = 1 200 000 cm³. Jeden liter má 1 000 cm³, preto ide o 1 200 l.', '150*20**3/1000')

q(9,2,'Vyrieš rovnicu 4x − 9 = 2(x + 3) + 1.', '8',['5','7','16'],'Pravá strana sa upraví na 2x + 7. Odčítame 2x a pripočítame 9. Z rovnosti 2x = 16 dostaneme x = 8.', '(2*3+1+9)/(4-2)')
q(9,2,'Druhý úsek je o 8 m dlhší než prvý. Tretí má dvojnásobok dĺžky prvého. Spolu merajú 68 m. Koľko metrov meria druhý úsek?', '23',['15','17','30'],'Prvý úsek označ x. Súčet x + (x + 8) + 2x = 68 dá 4x = 60. Prvý meria 15 m, druhý teda 15 + 8 = 23 m.', '(68-8)/4+8')
q(9,2,'Aké je najmenšie celé číslo x, ktoré spĺňa nerovnicu 11 − 3x < 2?', '4',['3','2','5'],'Odčítame 11 a dostaneme −3x < −9. Pri delení číslom −3 otočíme znamienko. Platí x > 3, takže najmenšie celé riešenie je 4.', '(2-11)/(-3)+1')
q(9,2,'Vyrieš rovnicu (x + 4)/3 − (x − 2)/6 = 5.', '20',['10','18','22'],'Vynásobíme obe strany šiestimi. Dostaneme 2(x + 4) − (x − 2) = 30, teda x + 10 = 30. Skúška po dosadení dá 8 − 3 = 5.', '6*5-2*4-2')

q(9,3,'Rampu tvorí prepona pravouhlého trojuholníka s odvesnami 2,4 m a 3,2 m. Koľko metrov meria rampa?', '4',['5,6','1,52','16'],'Podľa Pytagorovej vety je druhá mocnina dĺžky rampy 2,4² + 3,2² = 5,76 + 10,24 = 16. Dĺžka je √16 = 4 m.', '(2.4**2+3.2**2)**0.5')
q(9,3,'Pravouhlý trojuholník má preponu 17 cm a jednu odvesnu 8 cm. Aký obsah má v cm²?', '60',['68','120','72'],'Druhá odvesna meria √(17² − 8²) = √225 = 15 cm. Obsah je polovica súčinu odvesien, teda 8 × 15 : 2 = 60 cm².', '8*(17**2-8**2)**0.5/2')
q(9,3,'Valec a kužeľ majú rovnakú podstavu aj rovnakú výšku. Objem kužeľa je 24 dm³. Aký objem v dm³ majú obe telesá spolu?', '96',['72','48','80'],'Kužeľ má tretinu objemu valca s rovnakou podstavou a výškou. Valec preto má 3 × 24 = 72 dm³ a obe telesá spolu 72 + 24 = 96 dm³.', '3*24+24')
q(9,3,'Plný valec má objem 540 cm³. Z valca vyberieš kužeľ s rovnakou podstavou, ale polovičnou výškou. Aký objem v cm³ zostane?', '450',['360','270','90'],'Kužeľ s plnou výškou valca by mal tretinu objemu. Pri polovičnej výške má polovicu z tejto tretiny, teda 540 : 6 = 90 cm³. Zostane 540 − 90 = 450 cm³.', '540-540/3/2')

q(9,4,'Časy šiestich pretekárov sú 31, 28, 35, 30, 37 a 29 sekúnd. Aký je medián v sekundách?', '30,5',['30','31','31,67'],'Časy zoradíme od najmenšieho. Dostaneme 28, 29, 30, 31, 35, 37. Pri párnom počte spriemerujeme stredné hodnoty, (30 + 31) : 2 = 30,5 sekundy.', '(30+31)/2')
q(9,4,'Hodíš dvoma nezávislými spravodlivými šesťstennými kockami. Aká je pravdepodobnosť, že na oboch padnú rôzne hodnoty?', '5/6',['1/6','5/36','1/2'],'Z 36 usporiadaných možností je šesť rovnakých dvojíc, od (1, 1) po (6, 6). Rôzne hodnoty má 30 možností, teda 30/36 = 5/6.', '(6*6-6)/(6*6)')
q(9,4,'Graf ceny jazdy je priamka. Pri nule kilometrov je cena 3 € a pri štyroch kilometroch 9 €. Koľko eur stojí sedem kilometrov?', '13,5',['10,5','15,75','12'],'Za štyri kilometre sa cena zmenila o 9 − 3 = 6 €. Prírastok za kilometer je 6 : 4 = 1,50 €. Celková cena je 3 + 7 × 1,50 = 13,50 €.', '3+7*(9-3)/4')
q(9,4,'Ponuka A stojí 4 € plus 1,80 € za každý kilometer. Ponuka B stojí 9 € plus 0,80 € za kilometer. Pri akej dĺžke v kilometroch stoja rovnako?', '5',['4','9','6,25'],'Vzdialenosť označ x a porovnaj 4 + 1,80x = 9 + 0,80x. Rozdiel nástupných cien je 5 € a rozdiel sadzieb je 1 €/km. Ceny sa rovnajú pri 5 km.', '(9-4)/(1.8-0.8)')

q(9,5,'Dvaja pomocníci naplnia nádobu každý samostatne za 4 alebo za 12 minút. Za koľko minút ju naplnia spolu pri stálom prietoku?', '3',['8','4','6'],'Za minútu pritečie 1/4 a 1/12 nádrže, spolu 4/12 = 1/3 nádrže. Celá nádrž sa preto naplní za 3 minúty.', '1/(1/4+1/12)')
q(9,5,'Odvoz na výpravu stojí 18 € plus 0,60 € za kilometer. Po zľave 10 % z celej ceny zaplatíš 27 €. Koľko kilometrov sa jazdilo?', '20',['15','45','50'],'Zaplatených 27 € je 90 % pôvodnej ceny, preto pred zľavou odvoz stál 30 €. Na kilometre pripadá 30 − 18 = 12 €. Dvanásť eur pri sadzbe 0,60 €/km znamená 20 km.', '(27/0.9-18)/0.6')
q(9,5,'Na výpravu máš 54 €. Chceš si nechať rezervu 20 % z tejto sumy. Lístok stojí 12 €. Najviac koľko celých balíčkov po 4 € môžeš ešte kúpiť?', '7',['8','9','10'],'Rezerva je 54 × 0,20 = 10,80 €. Po lístku zostáva na balíčky 54 − 10,80 − 12 = 31,20 €. Sedem stojí 28 € a osem už 32 €.', '(54*0.8-12)//4')
q(9,5,'Rozpočet je 125 €. Z neho si odložíš rezervu 12 %. Deväť lístkov dostaneš s 20 % skupinovou zľavou z ceny 12 € za lístok. Koľko eur zostane mimo rezervy?', '23,6',['38,6','2','14,6'],'Prevádzkový rozpočet po rezerve je 125 × 0,88 = 110 €. Jeden zlacnený lístok stojí 12 × 0,80 = 9,60 €. Po zaplatení deviatich lístkov zostane 110 − 86,40 = 23,60 €.', '125*(1-0.12)-9*12*(1-0.20)')

def calculate(node):
    if isinstance(node, ast.Expression): return calculate(node.body)
    if isinstance(node, ast.Constant) and isinstance(node.value, (int,float)):
        return Fraction(str(node.value))
    if isinstance(node, ast.UnaryOp) and isinstance(node.op,(ast.UAdd,ast.USub)):
        return calculate(node.operand) * (-1 if isinstance(node.op,ast.USub) else 1)
    if isinstance(node, ast.BinOp):
        a,b=calculate(node.left),calculate(node.right)
        if isinstance(node.op,ast.Pow):
            if b.denominator == 1:
                return a ** int(b)
            if b == Fraction(1,2) and a >= 0:
                numerator,denominator=math.isqrt(a.numerator),math.isqrt(a.denominator)
                if numerator*numerator==a.numerator and denominator*denominator==a.denominator:
                    return Fraction(numerator,denominator)
            raise ValueError('A proof root must have an exact rational result')
        operations={ast.Add:operator.add,ast.Sub:operator.sub,ast.Mult:operator.mul,
                    ast.Div:operator.truediv,ast.FloorDiv:operator.floordiv}
        if type(node.op) in operations: return operations[type(node.op)](a,b)
    raise ValueError('Unsupported mathematical proof')

def number(value):
    return Fraction(value.replace('−','-').replace(',','.'))

def fingerprint(value):
    canonical=json.dumps(value,sort_keys=True,ensure_ascii=False,separators=(',',':')).encode('utf-8')
    return hashlib.sha256(canonical).hexdigest()

def legacy_snapshot():
    return json.loads(Path(__file__).with_name('legacy_108_fingerprints.json').read_text(encoding='utf-8-sig'))

def validate():
    assert QUESTION_COUNT_BEFORE_EXPANSION == 144
    assert len(ROWS)==216 and len({r['Id'] for r in ROWS})==216
    original=legacy_snapshot()
    current={r['Id']:r for r in ROWS}
    assert original['QuestionCount']==108 and len(original['Questions'])==108
    for question_id,digest in original['Questions'].items():
        assert question_id in current and fingerprint(current[question_id])==digest, ('legacy question changed',question_id)
    added=[r for r in ROWS if r['Id'] not in original['Questions']]
    expected_added={f'math-g{g}-s{s}-{i:02}' for g in (7,8,9) for s in range(6) for i in range(7,13)}
    assert {r['Id'] for r in added}==expected_added and all(r.get('MathProof') for r in added)
    assert len({r['Prompt'] for r in ROWS})==216, 'Repeated task wording'
    proofs=0
    for r in ROWS:
        assert len(r['Options'])==4 and len(set(r['Options']))==4, r['Id']
        assert len(r['Explanation'])>35 and r['SectionId']==f"section-{r['Subject']}"
        if r.get('MathProof'):
            expected=calculate(ast.parse(r['MathProof'],mode='eval'))
            actual=number(r['Options'][r['CorrectOption']])
            assert expected==actual, (r['Id'],expected,actual)
            assert len(set(map(number, r['Options']))) == 4, ('equivalent choices', r['Id'])
            proofs+=1
    for grade in (7,8,9):
        entries=[r for r in ROWS if r['Grade']==grade]
        assert len(entries)==72
        assert all(sum(r['Subject']==s for r in entries)==12 for s in range(6))
        assert all(sum(r['CorrectOption']==i for r in entries)==18 for i in range(4))
        assert {r['Difficulty'] for r in entries}=={1,2,3,4}
    return proofs

def main():
    parser = argparse.ArgumentParser(description="Verify the authored Numerion mathematics bank.")
    action = parser.add_mutually_exclusive_group()
    action.add_argument("--write-original", action="store_true",
                        help="Restore the default bank and original chapters. Overwrites the editable JSON files.")
    action.add_argument("--add-questions", action="store_true",
                        help="Append the textbook expansion to the editable bank and update the C# reference catalog.")
    arguments = parser.parse_args()
    proofs=validate()
    target=ROOT/'Assets/Lumen/Resources/Content/curriculum.json'
    if arguments.add_questions:
        data=json.loads(target.read_text(encoding='utf-8-sig'))
        assert data['SchemaVersion'] == 2 and isinstance(data['Questions'], list)
        existing={row['Id'] for row in data['Questions']}
        additions=[row for row in ROWS[QUESTION_COUNT_BEFORE_EXPANSION:] if row['Id'] not in existing]
        if additions:
            data['Questions'].extend(additions)
            data['QuestionCount']=len(data['Questions'])
            target.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8',newline='\n')
        write_reference_bank()
        print(f'NUMERION_MATH_CONTENT_VALIDATED: {len(additions)} questions appended, {proofs} arithmetic proofs checked.')
        return
    if not arguments.write_original:
        print(f'NUMERION_MATH_CONTENT_VALIDATED: {len(ROWS)} authored questions, {proofs} exact arithmetic proofs.')
        return
    data=dict(SchemaVersion=2,Focus='Matematika pre 7.–9. ročník ZŠ',
              GradeRange=[7,8,9],QuestionCount=len(ROWS),SourceUrl=SOURCE,
              ScopeNote='Pôvodné úlohy LUMEN; tematické rozdelenie upraviť podľa školského programu. Zahrnuté je aj opakovanie.',
              Sections=[dict(Id=f'section-{i}',Subject=i,Name=n,Description=d,UnlockLevel=1) for i,(n,d) in enumerate(STRANDS)],
              Questions=ROWS)
    lesson_source=(ROOT/'Assets/Lumen/Core/LessonCatalog.cs').read_text(encoding='utf-8')
    literal=r'"(?:[^"\\]|\\.)*"'
    lesson_pattern=rf'L\((7|8|9),\s*([0-5]),\s*({literal}),\s*({literal}),\s*({literal}),\s*({literal})\)'
    lessons=[]
    for match in re.finditer(lesson_pattern,lesson_source):
        grade,subject=int(match[1]),int(match[2])
        values=[json.loads(match[i]) for i in (3,4,5,6)]
        lessons.append(dict(Id=f'lesson-g{grade}-s{subject}',Grade=grade,Subject=subject,
                            Title=values[0],Explanation=values[1],WorkedExample=values[2],Takeaway=values[3],SourceUrl=SOURCE))
    assert len(lessons)==18 and len({l['Id'] for l in lessons})==18
    assert fingerprint(lessons)==legacy_snapshot()['LessonsSHA256'], 'The existing 18 lessons changed'
    data['Lessons']=lessons
    target.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8',newline='\n')
    lesson_target=target.parent/'lessons.json'
    lesson_text=json.dumps(dict(SchemaVersion=1,LessonCount=18,Lessons=lessons),ensure_ascii=False,indent=2)+'\n'
    if not lesson_target.exists() or lesson_target.read_text(encoding='utf-8')!=lesson_text:
        lesson_target.write_text(lesson_text,encoding='utf-8',newline='\n')
    write_reference_bank()
    print(f'NUMERION_MATH_CONTENT_VALIDATED: {len(ROWS)} questions and 18 original textbook chapters restored.')

def write_reference_bank():
    quote=lambda value:json.dumps(value,ensure_ascii=False)
    lines=['// Generated from the authored tasks in Tests/MathHarness/generate_content.py.',
           '// Regenerate with --add-questions; arithmetic proofs are validated before emission.',
           'namespace Lumen.Core','{','    internal static class QuestionBank','    {',
           '        internal static void Populate(ContentCatalog c)','        {']
    for r in ROWS:
        lines.append('            c.Add(new Question {')
        lines.append(f'                Id = {quote(r["Id"])}, Grade = {r["Grade"]}, Subject = (Subject){r["Subject"]}, AgeBand = AgeBand.Ages13To15, Difficulty = {r["Difficulty"]}, SectionId = {quote(r["SectionId"])},')
        lines.append(f'                Prompt = {quote(r["Prompt"])}, Options = new[] {{ '+', '.join(quote(v) for v in r['Options'])+' },')
        lines.append(f'                CorrectOption = {r["CorrectOption"]}, Explanation = {quote(r["Explanation"])}, SourceUrl = {quote(SOURCE)} }});')
    lines+=['        }','    }','}']
    (ROOT/'Assets/Lumen/Core/QuestionBank.cs').write_text('\n'.join(lines)+'\n',encoding='utf-8',newline='\n')

if __name__=='__main__': main()
