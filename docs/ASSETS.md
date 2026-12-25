# Pictures and sounds

All files exist already and are made by `Tools/make_assets.py`. A file can be replaced by a better one with the same name; any
square size works for the board, because the game scales by width. If a file is missing the game draws a simple shape or plays a
beep (missing music is silence).

## `Assets/Resources/Art` (PNG)

| File | Size | Use |
|---|---|---|
| arrow.png | 128 x 128 | Arrow pointing right: hint, gravity, on-screen arrows |
| bg_1.png | 1080 x 2400 | Background of world 1, Meadow; menus |
| bg_2.png | 1080 x 2400 | Background of world 2, Thorns |
| bg_3.png | 1080 x 2400 | Background of world 3, Warehouse |
| bg_4.png | 1080 x 2400 | Background of world 4, Sour orchard |
| bg_5.png | 1080 x 2400 | Background of world 5, Ruins |
| bg_6.png | 1080 x 2400 | Background of world 6, Mechanism |
| bg_7.png | 1080 x 2400 | Background of world 7, Orbit |
| bg_8.png | 1080 x 2400 | Background of world 8, Enigma; daily puzzles, ending |
| brick.png | 128 x 128 | Cracked brick |
| button.png | 128 x 128 | Button, white, stretched (corners = 3/8 of the side) |
| cap_0.png | 128 x 128 | Top of a wall, both ends free |
| cap_1.png | 128 x 128 | Top of a wall, another on the right |
| cap_2.png | 128 x 128 | Top of a wall, another on the left |
| cap_3.png | 128 x 128 | Top of a wall, between two others |
| circle.png | 128 x 128 | White disc: body of the snake, particles, hint counter (tinted) |
| crate.png | 128 x 128 | Crate |
| exit.png | 128 x 128 | Open portal (it turns) |
| exit_closed.png | 128 x 128 | Closed portal |
| fruit.png | 128 x 128 | Fruit |
| gate.png | 128 x 128 | Closed gate |
| gate_open.png | 128 x 128 | Open gate |
| head.png | 192 x 192 | Head of the snake, seen from above, looking right |
| icon_back.png | 128 x 128 | Back |
| icon_calendar.png | 128 x 128 | Puzzle of the day |
| icon_check.png | 128 x 128 | Daily puzzle done |
| icon_hint.png | 128 x 128 | Hint |
| icon_home.png | 128 x 128 | Home |
| icon_levels.png | 128 x 128 | Levels |
| icon_lock.png | 128 x 128 | Locked |
| icon_music.png | 128 x 128 | Music setting |
| icon_pad.png | 128 x 128 | On-screen arrows setting |
| icon_pause.png | 128 x 128 | Pause |
| icon_play.png | 128 x 128 | Play, next |
| icon_restart.png | 128 x 128 | Restart, again |
| icon_settings.png | 128 x 128 | Settings |
| icon_sound.png | 128 x 128 | Sound setting |
| icon_undo.png | 128 x 128 | Undo |
| logo.png | 1024 x 758 | Title on the home and ending screens |
| orb.png | 128 x 128 | Gravity orb |
| panel.png | 128 x 128 | Panel, white, stretched (corners = 3/8 of the side) |
| plate.png | 128 x 128 | Pressure plate (bottom of the cell) |
| sour.png | 128 x 128 | Sour berry |
| spike.png | 128 x 128 | Thorns |
| square.png | 16 x 16 | White square: joints of the body, board pattern (tinted) |
| star.png | 128 x 128 | Star earned |
| star_empty.png | 128 x 128 | Star missing |
| wall_0.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: none |
| wall_1.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: up |
| wall_2.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: right |
| wall_3.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: up, right |
| wall_4.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: down |
| wall_5.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: up, down |
| wall_6.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: right, down |
| wall_7.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: up, right, down |
| wall_8.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: left |
| wall_9.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: up, left |
| wall_10.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: right, left |
| wall_11.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: up, right, left |
| wall_12.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: down, left |
| wall_13.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: up, down, left |
| wall_14.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: right, down, left |
| wall_15.png | 128 x 128 | Wall, grey, tinted per world. Neighbours: up, right, down, left |

## `Assets/Icon` (PNG, not in Resources)

| File | Size | Use |
|---|---|---|
| icon.png | 512 x 512 | Full icon, also for the store |
| icon_background.png | 432 x 432 | Back layer of the adaptive icon |
| icon_foreground.png | 432 x 432 | Front layer of the adaptive icon |

## `Assets/Resources/Audio` (Ogg Vorbis, 44.1 kHz, mono)

| File | Seconds | Use |
|---|---|---|
| blocked.ogg | 0.10 | Move not possible |
| break.ogg | 0.26 | Brick crumbles |
| click.ogg | 0.04 | Button |
| die.ogg | 0.40 | Mistake |
| eat.ogg | 0.21 | Fruit |
| flip.ogg | 0.40 | Gravity turns |
| gate.ogg | 0.21 | Gate opens or closes |
| hint.ogg | 0.64 | Hint |
| land.ogg | 0.14 | End of a fall |
| move.ogg | 0.07 | Step |
| music_deep.ogg | 50.53 | Music of worlds 2, 4, 6, 8 and daily puzzles (loop) |
| music_menu.ogg | 41.74 | Music of the menus (loop) |
| music_play.ogg | 45.71 | Music of worlds 1, 3, 5, 7 (loop) |
| push.ogg | 0.16 | Crate pushed |
| sour.ogg | 0.32 | Sour berry |
| star.ogg | 0.55 | Star in the result |
| undo.ogg | 0.09 | Undo, back from a dead end |
| win.ogg | 1.74 | Level solved, ending |

## To add

| File | Use |
|---|---|
| `Assets/Resources/Fonts/Main.ttf` or `.otf` | Font of every text. It needs the accented letters of Italian and a licence for commercial use, to be listed in `LICENSES.md`. |
