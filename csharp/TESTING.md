# Wyniki sprawdzenia

Data: 2026-11-27. Windows, .NET SDK 9.0.304, konfiguracja Release.

Uruchomienie: `powershell -ExecutionPolicy Bypass -File .\scripts\project.ps1 Test`.

Kompilacja: **0 błędów, 0 ostrzeżeń**. Wszystkie **8 grup testów zaliczone**:

| Grupa | Zakres |
| --- | --- |
| Card change notifications | Powiadomienia IsFlipped i IsMatched |
| Boards, pairs and shuffle on all difficulties | Nazwy, wymiary, liczba kart i par, symbole, tasowanie, stan początkowy |
| Move counting, repeated clicks and matched cards | Liczenie ruchów, podwójne kliknięcie tej samej karty, blokada par, odrzucenie obcych kart |
| Mismatch delay and rapid clicks on all difficulties | Dwie karty widoczne przez około sekundę, blokada trzeciej, jednorazowy timer |
| Restart during mismatch on all difficulties | Zmiana poziomu, wyzerowanie stanu, anulowanie starego timera i odrzucenie starej karty |
| Clock starts at first flip and resets | Start przy pierwszej karcie, rzeczywiste ticki DispatcherTimer, reset do 00:00 |
| Win, frozen clock, dismiss and restart on all difficulties | Wszystkie pary, wynik, zatrzymanie czasu, zamknięcie komunikatu, kolejna gra |
| Real XAML bindings, card styles and window sizes | Prawdziwe MainWindow, ComboBox, komendy przycisków, UniformGrid, stany kart, panel wygranej i minimalny rozmiar okna; brak błędów bindingów |

Testy korzystają z prawdziwego wątku STA i kolejki Dispatcher, a nie z zastąpionych timerów.
Program testowy otwiera okno, wywołuje komendy powiązanych przycisków i zamyka okno po zakończeniu.
To testy automatyczne; nie symulują natywnego wejścia myszy i klawiatury.

Obrazy widoku zapisują się w `MemoryGame.Tests/bin/Release/net9.0-windows/screenshots/`.
Sprawdzono wizualnie rendery plansz 3×4, 4×4 i 4×6, minimalnego okna 4×6 oraz panelu wygranej.
Wszystkie karty mieszczą się w planszy; polskie etykiety i symbole są czytelne.

## Ręczna kontrola do wykonania — WPF-19

Poniższa lista pozostaje niewykonana. WPF-19 pozostawiono otwarte w Linear.
WPF-5–9 oraz WPF-12–18 są zakończone na podstawie implementacji i testów automatycznych.

- [ ] Uruchom aplikację i wybierz kolejno Łatwy, Średni i Trudny. Kliknij „Nowa gra” i sprawdź plansze 3×4, 4×4, 4×6.
- [ ] Rozpocznij dwie gry na tym samym poziomie i sprawdź różne układy.
- [ ] Kliknij tę samą kartę dwa razy: drugi klik nie zwiększa licznika.
- [ ] Odkryj różne symbole i klikaj szybko inne karty: trzecia karta nie odkrywa się, dwie pierwsze zakrywają się po sekundzie.
- [ ] Znajdź parę: pozostaje odkryta, ma zielony kolor i jest zablokowana.
- [ ] W trakcie opóźnienia zmień poziom i kliknij „Nowa gra”: karty, ruchy i czas resetują się.
- [ ] Wygraj na każdym poziomie: komunikat zawiera czas i ruchy, czas zatrzymuje się.
- [ ] Zamknij komunikat i rozpocznij nową grę.
- [ ] Zmień rozmiar okna; kontrolki i karty pozostają dostępne.
- [ ] Sprawdź Tab, Spację/Enter oraz skróty Alt+P i Alt+N.
