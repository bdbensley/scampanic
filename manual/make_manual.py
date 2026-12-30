#!/usr/bin/env python3
"""ScamPanic manual - classic style, original layout."""
import os
from reportlab.lib.pagesizes import LETTER
from reportlab.lib.units import inch
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.enums import TA_CENTER, TA_JUSTIFY
from reportlab.platypus import (SimpleDocTemplate, Paragraph, Spacer,
                                PageBreak, HRFlowable)
from reportlab.lib import colors

OUT = os.path.expanduser("~/workspace/your_files/scampanic-manual.pdf")
title = ParagraphStyle("title", fontName="Times-Bold", fontSize=32, leading=36, alignment=TA_CENTER)
subtitle = ParagraphStyle("sub", fontName="Times-Italic", fontSize=14, leading=18, alignment=TA_CENTER)
h1 = ParagraphStyle("h1", fontName="Times-Bold", fontSize=16, leading=20, spaceBefore=18, spaceAfter=8)
body = ParagraphStyle("body", fontName="Times-Roman", fontSize=11.5, leading=15.5, alignment=TA_JUSTIFY, spaceAfter=7)
center = ParagraphStyle("center", parent=body, alignment=TA_CENTER)
def P(t, s=body): return Paragraph(t, s)

story = [Spacer(1, 1.6*inch), P("ScamPanic", title), Spacer(1, .2*inch),
         P("The Panic Button for Fake Virus Warnings", subtitle),
         Spacer(1, .4*inch), HRFlowable(width="60%", color=colors.black),
         Spacer(1, .4*inch),
         P("Instruction Manual — Version 1.0", center),
         P("For Windows 7 SP1, Windows 10 and Windows 11", center),
         Spacer(1, 1.2*inch),
         P("By Brett Bensley and Mark Bensley", center),
         PageBreak()]

chapters = [
("1. The Scam This Stops",
 "A web page fills the screen with a fake Microsoft warning: your PC is "
 "infected, your banking information is at risk, call this number at once. "
 "The page may speak, beep, refuse to close, and come back when the browser "
 "offers to restore pages. The computer is almost certainly not infected. "
 "The page is lying, and the phone number is the trap: the person who "
 "answers will ask for remote access and money. <b>Never call the number. "
 "Microsoft never puts a phone number on a warning.</b>"),
("2. Installing and Starting",
 "Unzip the distribution file and double-click ScamPanic.exe. The first "
 "time, Windows SmartScreen may say Windows protected your PC, because the "
 "program is unsigned: click More info, then Run anyway. Leave ScamPanic "
 "running; it sits in the system tray by the clock. Turn on Start with "
 "Windows so it is already there before any scam page, and use the "
 "Desktop shortcut button to make a PANIC shortcut whose Ctrl+Alt+P "
 "hotkey Windows Explorer itself watches, even if ScamPanic was closed. "
 "Finally, click Add ScamPanic to PATH once. No administrator "
 "permission is needed; it adds ScamPanic's folder to your own user "
 "PATH so Task Manager can launch it by name (Chapter 4). Clicking the "
 "button again removes it. Test it once after setup, as described "
 "there; programs already running keep the old PATH, so if Task "
 "Manager cannot find scampanic, sign out and back in, or restart, "
 "once."),
("3. The Panic Button",
 "When the fake warning appears, <b>tap Esc five times fast</b>. That "
 "is the trick: a scam page holds fullscreen and may swallow ordinary "
 "hotkeys, so ScamPanic watches the keyboard at a low level, before the "
 "browser, for Esc five times, F9 three times, Ctrl+Alt+P, "
 "Ctrl+Alt+Esc, or Win+Shift+P. It also keeps a watchdog eye on the screen: a fullscreen "
 "browser window titled like a fake warning brings ScamPanic to the "
 "front by itself. Then click the big red PANIC button, or confirm the "
 "prompt. ScamPanic "
 "asks first, and warns that unsaved work in web pages will be lost. Say "
 "yes and it captures the web addresses in the browser session, closes "
 "Edge, Chrome, Firefox, Brave, Opera and Vivaldi, and removes the "
 "restore-session files so the scam cannot reload. History, bookmarks, "
 "passwords and cookies are not deleted."),
("4. The Task Manager Route",
 "If no key reaches ScamPanic, Windows itself will break you out. "
 "Press <b>Ctrl+Shift+Esc</b> to open Task Manager, or "
 "<b>Ctrl+Alt+Delete</b> and choose Task Manager. Click <b>Run new "
 "task</b> (on Windows 10: File, then Run new task), type "
 "<b>scampanic --panic</b> and press Enter. ScamPanic opens straight "
 "to the panic prompt and does the same cleanup, even if it was not "
 "running. Plain <b>scampanic</b>, without --panic, just opens the "
 "window. This works only after the one-time Add ScamPanic to PATH "
 "setup in Chapter 2, which puts ScamPanic's folder on your own user "
 "PATH, no administrator permission needed. Ctrl+Shift+Esc is "
 "deliberately not intercepted by ScamPanic, so Task Manager always "
 "opens. Ctrl+Alt+Delete can never be intercepted by any program; "
 "Windows reserves it. That is the point of this route: Windows "
 "breaks you out, ScamPanic cleans up."),
("5. Picking the Right Address",
 "The list shows addresses found in the session, scam-looking ones first. "
 "The top one is usually the culprit, but check: if you recognize your "
 "bank or webmail, do not report or block that. Click the address that "
 "matches the warning page."),
("6. Reporting the Site",
 "Three buttons open the report pages: Google Safe Browsing (gets browser "
 "warnings put on the site), Microsoft's scam report (for the fake "
 "Microsoft name and phone number), and the FTC. The scam address is "
 "copied to the clipboard; paste it into the form. Reporting does not "
 "guarantee a takedown, but these reports are how the warnings and "
 "suspensions happen."),
("7. Blocking the Site on This Computer",
 "Block this site adds the domain to the Windows hosts file, pointed at "
 "nowhere. Windows asks for administrator permission. A backup of the "
 "original hosts file is kept, and Undo hosts block removes only what "
 "ScamPanic added. Scammers rotate domains, so blocking is a seat belt, "
 "not a cure; reporting still matters."),
("8. Afterward",
 "Reopen the browser normally. If it offers to restore pages, decline. "
 "Check the browser's notification permissions and remove anything you do "
 "not recognize; that is how many of these warnings return. Run a Windows "
 "Security full scan for peace of mind. Every incident is logged in "
 "%AppData%\\ScamPanic\\incidents.txt, handy if you report it later or a "
 "technician asks what happened."),
("9. If You Called the Number",
 "ScamPanic cannot undo that. Hang up, do not let them back in, contact "
 "your bank about any payment, change important passwords from a clean "
 "device, and have the computer checked by someone you trust. This is "
 "exactly the case the program exists to prevent next time."),
("10. Honest Limits",
 "The captured address is the most likely one, not a certainty. Report "
 "forms cannot be fully prefilled. A hosts block covers one domain on one "
 "computer. ScamPanic is not antivirus software and does not clean an "
 "infected machine. And no program can intercept Ctrl+Alt+Delete: "
 "Windows reserves it as the secure attention sequence. If every "
 "ScamPanic trigger is somehow swallowed, the Task Manager route "
 "(Chapter 4) still works, because Windows opens Task Manager "
 "itself; Alt+F4 may close the browser, but run ScamPanic afterward "
 "to clear the restore-session and report the site."),
("11. Support",
 "ScamPanic is free. If it saved you or your family a scare, contributions "
 "are welcome: Venmo @Brett-Bensley-2, or PayPal "
 "https://www.paypal.me/BrettBensley or bdbensley@gmail.com."),
]
for head, text in chapters:
    story.append(P(head, h1)); story.append(P(text))

terms = open(os.path.expanduser("~/workspace/scampanic-windows/TERMS.txt")).read()
story.append(PageBreak())
story.append(P("Appendix: Terms of Use, Disclaimer, and Limitation of Liability", h1))
for para in terms.split("\n\n"):
    story.append(P(para.replace("\n", " ")))

def footer(canvas, doc):
    canvas.saveState()
    canvas.setFont("Times-Roman", 9)
    canvas.drawCentredString(LETTER[0]/2, 0.55*inch,
        "ScamPanic Manual — Brett Bensley and Mark Bensley — page %d" % doc.page)
    canvas.restoreState()

SimpleDocTemplate(OUT, pagesize=LETTER, topMargin=.8*inch,
                  bottomMargin=.8*inch, leftMargin=.9*inch,
                  rightMargin=.9*inch, title="ScamPanic Manual",
                  author="Brett Bensley and Mark Bensley").build(
                  story, onFirstPage=footer, onLaterPages=footer)
print("wrote", OUT)
