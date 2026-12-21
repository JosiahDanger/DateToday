<img width="128" height="128" alt="DateToday Logo" src="https://github.com/user-attachments/assets/19448ad7-3e0b-4579-b897-d04074c52365" />

This branch hosts DateToday 2.0, which is currently in development.

---

A [FOSS](https://en.wikipedia.org/wiki/Free_and_open-source_software) app for **people who just want to display the date, time, or day of the week directly on their desktop.**

- Beautiful and lightweight
- No bullshit anti-features
- Quality software written the old-fashioned way

## Features

- Extensive date / time format configuration.
- Customise typeface family, size, weight; text alignment, colour, and shadow.
- Choose one of three gorgeous text rendering modes.
- Drag the widget to any monitor; it will never go off-screen.
- Anchor to your desktop any one of the widget's four corners. If the widget changes in size, the selected corner will remain fixed in place.
- Settings are saved and restored automatically, including where and on which monitor the widget is displayed.
- The app's theme adjusts to that of your operating system.
- Supports high-DPI monitors.
- A [portable application](https://en.wikipedia.org/wiki/Portable_application). Just run the executable. No installation necessary.
- The executable is less than 11 MB in size.
- The groundwork has been laid for future translations into different languages.

## Use Cases

- Do you find it *mildly inconvenient* that you need to click the clock on your taskbar in order to find out what the current date is, or what day of the week it is?
  - DateToday can make this information readily available whenever your desktop is visible.

- Are you into the aesthetic desktop customisation scene? Perhaps you use [Wallpaper Engine](https://www.wallpaperengine.io/en)?
  - DateToday will make a charming addition to your screen.

- Are you a streamer? Would you like your viewers to know what your current local time is?
  - DateToday can be captured like any other window by software such as [OBS Studio](https://obsproject.com/).

- Do you find it difficult to meet deadlines?
  - DateToday can remind you plainly of the current date, in such a way that it won't slip your mind.

- Does your minimal Linux desktop environment not provide a convenient means of checking the date or time?
  - DateToday only occupies about 62 MB of RAM while running, so you'll have plenty of overhead for watching gay furry porn on your ThinkPad X220.

---

### Privacy

The app collects no data whatsoever, nor does it connect to the internet. This will never change in the future.

### Platform Support

I perform Windows builds, test them, and distribute them via GitHub. I want to do the same for Linux builds in the future. I anticipate that macOS and Linux builds will compile successfully, but I haven't tried yet.

### Under the Hood

- Avalonia 12
- .NET 11
- NativeAOT
- Community MVVM Toolkit
- Proper MVVM architecture
- XML source code documentation

### My Position on AI Use

This is not a [vibe-coded](https://en.wikipedia.org/wiki/Vibe_coding) app. AI is **not** used for source code generation.

However…

- I use AI to **provide code reviews of my own pending changes**.
- I use AI to **identify the causes of bugs, and propose solutions**.
- I sometimes **choose independenly to manually implement changes proposed by AI**.

I do not use AI for any other purposes.

### Special Thanks

DateToday 2.0 would not have been possible without the work of these two individuals.

- [PeaceShi](https://github.com/peaceshi)

  - Maintains statically-linked builds of ANGLE and Skia Sharp for Avalonia.
  - Provides an [example NativeAOT deployment configuration for Avalonia apps on the Windows x64 platform](https://github.com/peaceshi/Avalonia-NativeAOT-SingleFile/blob/main/MinimalAotSample/Directory.Build.props).

- [rosslight GmbH](https://github.com/rosslight)

  - Maintains the [Darp.CommunityToolkit.MvvmValidator](https://github.com/rosslight/Darp.CommunityToolkit.MvvmValidator) package.
