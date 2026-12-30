# ScamPanic for Windows

A panic button for fake Microsoft / virus-warning tech-support scam pages
that lock up the browser and demand you call a phone number.

**Never call the number.** If the warning locks the screen, tap **Esc five
times fast** — or Ctrl+Alt+P, Win+Shift+P, or F9 three times.

## Download

Windows 7 SP1, 10 or 11 (.NET Framework 4.8): download
scampanic-windows-distribution.zip from the Releases page, unzip, double-click
ScamPanic.exe. Source code is in this repository and in
scampanic-windows-source.zip. The instruction manual is scampanic-manual.pdf.
Print the counter card (color or black-and-white) and keep it by the computer:
DO NOT CALL THE NUMBER, tap Esc five times fast.

## What it does

1. Captures web addresses from the browser's session files and window
   titles before closing anything, scam-looking ones first.
2. Closes Edge, Chrome, Firefox, Brave, Opera and Vivaldi (after asking,
   and warning that unsaved web-page work will be lost).
3. Deletes only the browsers' restore-session files, so "restore pages"
   cannot bring the scam back. History, bookmarks, passwords and cookies
   are not touched.
4. Opens the Google Safe Browsing, Microsoft scam, and FTC report pages,
   with the scam address copied to the clipboard to paste into the form.
5. Optionally blocks the scam domain in the Windows hosts file
   (administrator permission; one-button undo; a backup of the original
   hosts file is kept as hosts.scampanic-backup).
6. Logs every incident to %AppData%\ScamPanic\incidents.txt.

## Getting ScamPanic's attention (the hard part)

A scam page holds fullscreen and may use the browser's Keyboard Lock to
swallow ordinary hotkeys, so ScamPanic layers four triggers:

1. **Low-level keyboard hook** — sees keys before the foreground app:
   Esc tapped 5 times fast, F9 tapped 3 times, Ctrl+Alt+P, Ctrl+Alt+Esc,
   Win+Shift+P. (Ctrl+Shift+Esc is deliberately left alone: Windows
   opens Task Manager with it, for route 5 below.)
2. **Registered hotkeys** Ctrl+Alt+P and Win+Shift+P as a fast path.
3. **Watchdog** — every second it checks the foreground window; a
   fullscreen browser window whose title sounds like a fake warning
   (Windows Security, virus, call 1-888...) brings ScamPanic to the
   front with the panic prompt, no keys needed.
4. **Desktop shortcut with Explorer hotkey** Ctrl+Alt+P, which launches
   ScamPanic even if it was not running, plus a **Start with Windows**
   toggle so it is in the tray before any scam page.
5. **Task Manager route (PATH)** — the breakout that always works,
   because Windows itself opens Task Manager. One-time setup: click
   **Add ScamPanic to PATH** in the program. No administrator
   permission is needed; it adds ScamPanic's folder to your own user
   PATH, and clicking again removes it. Then, when a warning locks
   the screen: press **Ctrl+Shift+Esc** (or Ctrl+Alt+Delete, then
   Task Manager), click **Run new task** (Windows 10: File > Run new
   task), type `scampanic --panic` and press Enter. ScamPanic opens
   straight to the panic prompt, even if it was not running. Plain
   `scampanic` just opens the window. Programs already running keep
   the old PATH, so test it once after setup; if Task Manager cannot
   find scampanic, sign out and back in, or restart, once.

Honest limits: **Ctrl+Alt+Delete can never be intercepted** — it is
Windows' secure attention sequence, handled by Winlogon before any
program sees it. That is exactly why the Task Manager route exists:
Windows breaks you out, then `scampanic --panic` does the cleanup and
reporting. Alt+F4 may also close the browser, but then still run
ScamPanic to clear the restore-session.

## Requirements

Windows 7 SP1, 10 or 11 (.NET Framework 4.8). Unzip, double-click
ScamPanic.exe. First run, Windows SmartScreen may say "Windows protected
your PC" because the program is unsigned: click "More info", then
"Run anyway".

## Honest limits

- The captured address is the most likely one from the session files;
  check the list and pick the right one before reporting or blocking.
- Report forms cannot be fully prefilled; the address is put on the
  clipboard for pasting.
- A hosts block stops this computer reaching that domain; scammers
  rotate domains, so reporting matters too.
- ScamPanic is not antivirus. If you called the number, gave remote
  access, or entered payment/password details, contact your bank,
  change passwords from a clean device, and get the PC checked.
- Also remove unknown browser notification permissions — that is how
  many of these warnings return.

By Brett Bensley and Mark Bensley.
Support our efforts: Venmo @Brett-Bensley-2, or PayPal
https://www.paypal.me/BrettBensley or bdbensley@gmail.com.

## License

Source code is dual-licensed under MIT or Apache-2.0, at your option
(LICENSE-MIT, LICENSE-APACHE). The Terms below supplement the license for
use of the program; if they conflict, the license governs the source code.

## Terms

TERMS OF USE, DISCLAIMER, AND LIMITATION OF LIABILITY

1. Acceptance. By installing, copying, or using ScamPanic you accept these terms.
2. As is. ScamPanic is provided "as is" and "as available", without warranty of any kind, express or implied. No promise is made that it is error-free, that it will capture every scam address, block every scam site, or remove every trace of a scam page.
3. What it does. ScamPanic closes web browsers, deletes browser restore-session files so pages do not reopen, and can add a domain to the Windows hosts file. Closing a browser can lose unsaved work in web pages. You are responsible for deciding when to use it.
4. Verify. Check the captured address before reporting or blocking; session files can contain other addresses. Reporting a site does not guarantee it will be taken down.
5. Backups and data. Keep backups of anything important. The authors are not responsible for lost or corrupted data, however caused.
6. Security. ScamPanic is not antivirus software and does not clean an infected computer. If you called a scam number, gave remote access, or entered payment or password details, contact your bank, change passwords from a clean device, and get the computer checked.
7. Lawful use. Use ScamPanic only on computers you own or are authorized to service, and only to block sites you believe are fraudulent.
8. No professional advice. Nothing in ScamPanic is legal, financial, or security advice for your specific situation.
9. Liability. To the fullest extent permitted by law, the authors are not liable for any damages arising from use of ScamPanic, including lost data, lost profits, or losses to scammers. Total liability is capped at the amount you paid for the program, which may be nothing. Some jurisdictions do not allow these limits, so they may not fully apply to you.
10. Support and law. Support and updates are a courtesy only; contributions create no warranty or contract. These terms are not legal advice; consult your own attorney for advice about your situation.

By Brett Bensley and Mark Bensley. Support our efforts: Venmo @Brett-Bensley-2, or PayPal https://www.paypal.me/BrettBensley or bdbensley@gmail.com.
