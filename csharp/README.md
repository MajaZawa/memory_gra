# Gra Memory — WPF

Prosty projekt szkolny w C#, WPF i MVVM. Interfejs jest po polsku.
Wymagany Windows oraz .NET SDK 9 (lub Visual Studio 2022 17.14+ z obsługą aplikacji desktopowych .NET).

## Uruchomienie

Otwórz `MemoryGame.sln` w Visual Studio i wybierz MemoryGame jako projekt startowy.
Możesz też uruchomić z PowerShell w folderze projektu:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\project.ps1 Run
```

Skrypt korzysta z już zainstalowanego SDK. Paczki NuGet, pliki tymczasowe i cache CLI zapisuje
w lokalnym folderze `.tools` (na D: przy obecnej lokalizacji projektu). Nie instaluje SDK na C:.

## Zasady

Wybierz Łatwy (3×4, 6 par), Średni (4×4, 8 par) albo Trudny (4×6, 12 par),
następnie kliknij „Nowa gra”. Zmiana wyboru zaczyna obowiązywać przy nowej grze.
Odkrywaj po dwie karty. Para zostaje odkryta, a różne symbole zakrywają się po sekundzie.
Podczas oczekiwania kolejne kliknięcia są ignorowane. Jeden ruch to odkrycie dwóch różnych kart.
Stoper startuje przy pierwszej karcie i zatrzymuje się po wygranej.
„Nowa gra” działa również podczas oczekiwania na zakrycie kart.
Po wygranej można zamknąć komunikat i rozpocząć kolejną grę.
Do obsługi klawiaturą służą Tab, Enter/Spacja; Alt+P wybiera poziom, Alt+N rozpoczyna grę.

## Kod

- `Models/CardModel.cs`: identyfikator i symbol pary oraz stan karty.
- `Models/Difficulty.cs`: trzy konfiguracje planszy.
- `ViewModels/GameViewModel.cs`: kolekcja kart, tasowanie Fisher-Yates, komendy,
  porównywanie par, dwa DispatcherTimery i Stopwatch do pomiaru rzeczywistego czasu.
- `Views/MainWindow.xaml`: bindingi, UniformGrid, szablon karty i komunikat wygranej.
- `Views/MainWindow.xaml.cs`: inicjalizacja okna i zatrzymanie timerów przy zamknięciu.
- `MemoryGame.Tests`: prosty program testowy bez dodatkowego frameworka testów.

CommunityToolkit.Mvvm dostarcza ObservableObject, ObservableProperty i RelayCommand.
Logika gry jest w ViewModelu. Komunikat wygranej jest wiązanym panelem XAML.

## Sprawdzenie

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\project.ps1 Test
```

Testy uruchamiają się na Windows w wątku STA i korzystają z prawdziwej kolejki Dispatcher.
Sprawdzają poziomy, pary, tasowanie, ruchy, opóźnienie, blokadę trzeciego kliknięcia,
restart w trakcie opóźnienia, stoper, wygraną i bindingi widoku.
Zwracają kod 1 przy błędzie. Wyniki i lista ręcznej kontroli: `TESTING.md`.