# Feature Checklist — PrismOverlay

Status legend:
- **Implemented (Needs Visual Check)**: Built and smoke-tested; requires user verification on desktop.
- **Implemented & Tested**: Automated unit tests passed + built cleanly.
- **In Progress / Pending**: Scheduled for upcoming phase.

| # | Feature | Phase | Status | Notes |
|---|---------|-------|--------|-------|
| 0 | Real-Time Live Blurred Background | 1 | Implemented (Needs Visual Check) | `LiveCaptureBackdropService` (`WDA_EXCLUDEFROMCAPTURE` + GPU `BlurEffect`, 0–55px radius) |
| 1 | Daily Task Planner | 3 | Implemented (Needs Visual Check) | Circular checkboxes, animated checkmark & strikethrough, SQLite persisted |
| 2 | Quick Notes | 3 | Implemented (Needs Visual Check) | Auto-saving notes in SQLite |
| 3 | Calendar | 3 | Implemented (Needs Visual Check) | Month grid with today highlight |
| 4 | Hydration Tracker (Glass/Sip/Bottle/ml + Gauge) | 3/v0.2 | Implemented (Needs Visual Check) | Unified ml SQLite log, animated glass & gauge |
| 51 | Medicine Reminder | v0.2 | Implemented (Needs Visual Check) | Top-left beside Hydration; 3D icons, Take/Undo, CSV export |
| 5 | Pomodoro Timer | 3 | Implemented (Needs Visual Check) | Circular SVG arc, timestamp-accurate when hidden |
| 6 | Favourite Links | 3 | Implemented (Needs Visual Check) | Clickable browser shortcuts, SQLite seeded & persisted |
| 7 | Countdowns | 3 | Pending | SQLite schema ready; UI tile next |
| 8 | Reminders | 3 | Pending | Native toast notifications next |
| 9 | Now Playing Media Player (SMTC) | 4 | Implemented (Needs Visual Check) | Real Windows SMTC metadata, artwork, Play/Pause/Next/Prev |
| 10 | Master Volume Control | 4 | Implemented (Needs Visual Check) | Real Windows Core Audio (`IAudioEndpointVolume`) + Mute |
| 11 | Per-Application Volume Mixer | 4 | Pending | Next |
| 12 | Live Audio Visualizer (WASAPI + FFT) | 4 | Pending | Next |
| 13 | CPU / GPU / RAM Monitor | 5 | Implemented (Needs Visual Check) | Real CPU (`GetSystemTimes`) & RAM (`GlobalMemoryStatusEx`); GPU next |
| 14 | Battery Status | 5 | Implemented (Needs Visual Check) | Real `GetSystemPowerStatus` |
| 15 | Brightness Slider | 5 | Pending | WMI / DDC-CI next |
| 16 | Network Speed Monitor | 5 | Implemented (Needs Visual Check) | Real `NetworkInterface` down/up KB/s |
| 17 | Clipboard History | 6 | Pending | Next |
| 18 | Calculator | 6 | Implemented & Tested | `SafeCalculator` (5 unit tests passed) + Dock popup |
| 19 | Universal Search & Command Palette | 6 | Implemented (Needs Visual Check) | Filters tasks + safe commands (`water +1`, `volume N`, `timer N`, `theme X`, `focus`) |
| 20 | Focus Mode | 7 | Implemented (Needs Visual Check) | Focus toggle in dock & command palette |
| 21 | Custom Workspaces | 7 | Partial | Header workspace pills (`Personal`, `Study`, `Work`, `Gaming`) |
| 22 | Custom Quick Actions | 6 | Pending | Next |
| 23 | Mini Floating Mode | 7 | Pending | Next |
| 24 | Custom Widgets Library | 7 | Pending | Next |
| 25 | Audio Output Switcher | 4 | Pending | Next |
| 26 | Daily Activity Report | 7 | Pending | Next |
| S1 | Automatic Windows Startup | 1 | Implemented (Needs Visual Check) | `HKCU\...\Run` with `--tray`, toggle in Settings |
| S2 | Interactive Checklist & Animations | 2/3 | Implemented (Needs Visual Check) | `TaskItemRow` circular check + strikethrough |
| S3 | 4 Switchable Themes | 2 | Implemented (Needs Visual Check) | Liquid Glass, Fluent Acrylic, Minimal Frosted, Futuristic |
| S4 | Custom Background Modes | 2 | Implemented (Needs Visual Check) | Live Blur, Custom Image, Gradient |
| S5 | In-App Settings Studio | 2 | Implemented (Needs Visual Check) | Glass drawer with Blur/Dimming/Tint, Startup, Diagnostics |
