# Kontoregnskab til Windows

Kør `Start-KontoUdtog.bat` for at bygge og starte appen. Første gang kræver internetadgang for at hente .NET-pakker. Windows skal have Microsoft Edge WebView2 Runtime installeret.

Appen åbner i sit eget Windows-vindue og importerer automatisk alle PDF-filer under `KontoUdtog\Kontoudskrifter` ved opstart. Startfilen kan ændres, hvis PDF-mappen har en anden placering. Posteringer gemmes lokalt i appens WebView2-profil.

Når appen startes med `Start-KontoUdtog.bat`, gemmes `ManuelleKategoriseringer.json` automatisk ved siden af projektets `index.html`. Den udgivne app bruger sin egen mappe, hvis den startes direkte uden startfilen. Appen behøver ikke åbnes i en ekstern browser.
