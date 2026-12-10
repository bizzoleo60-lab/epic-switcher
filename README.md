# Epic Switcher

App Windows per cambiare account su Epic Games, Xbox Cloud Gaming e Gmail.

- `EpicSwitcher.cs` - codice dell'app (compilato sul PC da `Crea EXE.bat`)
- `version.txt` - versione pubblicata: l'app la controlla all'avvio e ogni 15 minuti
- `icon.b64` - icona dell'app (icon.ico in base64)

Per pubblicare un aggiornamento: aggiorna `EpicSwitcher.cs` (con il nuovo `AssemblyVersion`) e poi `version.txt` con lo stesso numero.
