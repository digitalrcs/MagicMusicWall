# Changes

## 1.0.5 — App updates and queue selection

- Check for stable GitHub releases at startup or on demand. Download and verify signed updates before choosing when to restart.
- Mark the current queue entry independently of selection. Right-clicking a different song targets that song alone, and removing it keeps playback uninterrupted.

## 1.0.4 — Signed Windows release

- Sign the Windows app, project DLLs, installer and embedded uninstaller with Azure Artifact Signing. The portable and USB packages include the signed binaries.
- Verify the publisher and timestamp before packaging and document how to check the Windows signature.

## 1.0.3 — Bluetooth audio from the web remote

- Search for Bluetooth audio devices near the PC from the full web remote, reconnect saved speakers or start Windows pairing, then choose **Use output** to switch playback.

## 1.0.2 — Independent mini player

- Keep the always-on-top mini player visible when the main window is minimized, and restore an existing minimized mini player when reopened. Closing the main window still closes both windows.

## 1.0.1 — Mini player placement and current documentation

- Keep the Music list and Playing music · visuals radio buttons together; place Mini player after both options.
- Refresh the main-window screenshots and correct outdated playlist, queue and navigation instructions throughout the current guides.
- Remove retired screenshots from the repository, offline documentation and existing Windows installations during upgrade. Preserve the historical changelog and third-party notices.
- Derive the third-party source package's default version from the application instead of using an obsolete fixed version.


## 1.0.0 — Listening sessions and production usability

- Restore the exact queue, repeated entries, current occurrence and position; start paused by default, with optional automatic resume. Atomic periodic session checkpoints and recovery copy.
- Queue play-next, repeat-one, drag reorder, multi-remove, search, explicit deduplication and undo. Saved playlists preserve repeated tracks and order.
- Resizable/collapsible side panels, compact spacing, bottom audio output, embedded artwork, library filtering/sorting/grouping, mini player, fullscreen visuals, motion pause and keyboard/media-key controls.
- Manage folders includes progress/cancel, removal preview and undo. Library health reviews unavailable files, metadata gaps and possible duplicates; reviewed relinking keeps playlist identity.
- Favorites, local play history, smart playlists and local M3U/M3U8 import/export. Optional watched-folder rescans.
- Unified song-detail tabs, a resizable article reader, retained guarded file-tag editors, and consistent row activation.
- Web queue paging beyond 500 entries, persistent browser queues, reconnect feedback, repeat-one/play-next/undo and restricted guest queue links enforced by the server.
- Reusable AI playlist requests, explicit quick/whole-collection scope, queued-track exclusion; constellation remembers exploration and optionally follows playback.
- Optional ReplayGain track normalization with peak protection; playback-output test tone. Private library/settings/session ZIP backup and validated restore with recovery copy.
- Refreshed guides and demonstration screenshots; expanded unit, native-session, digital-audio and browser regressions. Physical Bluetooth/TV behavior remains hardware dependent; no gapless/crossfade guarantee.

## 0.9.10

- Add click-to-seek and a live formatted time preview while dragging the playback slider. Show duration-based time marks below the bar and cancel abandoned or stale-track drags safely.

## 0.9.9

- Apply Shuffle to an already-playing queue for desktop Next, remote Next and automatic song advancement. Choose from remaining queue entries without repeats in the current pass; keep visible queue order aligned with playback history.

## 0.9.8

- Drive Franky's mouth from the 300–3,400 Hz vocal-presence range while floating notes and body bounce continue to follow the full mix. This is frequency filtering, not isolated vocals.

- Make Visual power fill the available panel height, enlarge its handle, and use 0.01 steps with two-decimal feedback and precise + / − buttons. Track clicks move by 0.05 instead of 0.5.

## 0.9.7

- Add a vertical Visual power slider beside the animation, from 0.5× to 3.0× with a stronger 1.6× default. Remember the setting and apply it to all ten visuals without changing audio volume.
- Make Franky's singing mouth larger and quicker to open/close, following relative loudness so louder music does not leave it stuck wide open. Preserve a quiet-output gate.

## 0.9.6

- Add Franky sings: adapt the original ESP32 Franky frog with an audio-driven singing mouth, body bounce and floating notes.
- Add Fine spectrum with 192 distinct frequency bands and thin bars, keeping the existing Spectrum unchanged.
- Increase mountain peak movement and shorten its release so it reacts more clearly between musical beats.

## 0.9.5

- Collapse sidebar tool buttons vertically to give playlists more room; remember the expanded state.
- Switch the collection between its folder/file list and eight live playback visuals, including spectrum, waveform, orbit rings and a star voyage.
- Capture only the selected local Windows output for visuals, without changing playback routing. Release capture on pause, list view, minimize and shutdown; provide explicit reconnect and capture status.

## 0.9.4

- Move AI search activity into a temporary owned popup that closes on completion, cancellation or failure. Closing the popup cancels the search.
- Give the AI assistant one page scrollbar for controls and results; remove the fixed split sections and internal list scrollbars.

## 0.9.3

- Show an animated progress bar and prominent AI search status panel, with distinct working and stopping states.
- Put the explanation below Recommend in a visible bordered panel. Keep status and results reachable when search controls need scrolling.
- Disable duplicate recommendation requests while searching and restore controls after completion, cancellation or failure.

## 0.9.2

- Group the AI request, search scope, song/folder selection and song limit within a full-width bordered section.
- Give the search list its own border, separate the control groups, and use lighter, thicker borders for visibility against the dark theme.

## 0.9.1

- Choose indexed songs and folders for AI recommendations; carry selected collection items into the assistant.
- Show validated matches after every batch, with an option to stop at the requested count or review the complete scope. Cancellation preserves the preview without automatically playing partial results.
- Apply the dark theme to AI windows and replace the bright scope dropdown with a dark selection list.

## 0.9.0

- Add an optional AI playlist assistant scoped to the music library, current queue, or saved playlist, with reviewable recommendations, queue actions and explicit play actions.
- Add provider settings for LM Studio, OpenAI, Claude, DeepSeek and OpenAI-compatible services, model discovery and Windows-protected API keys.
- Review inventories in cancellable batches using tags, MusicBrainz evidence, cached tempo estimates and clearly labeled saved AI interpretations. Reject unknown song IDs and recheck file availability before queueing.
- Add saved AI song notes with provider/model/date and a MusicBrainz web-lookup action. Notes stay separate from verified metadata and original media tags.
- Include expanded getting-started, FAQ and AI documentation in the offline help.
- Validation: clean build, nine focused tests and live LM Studio requests with synthetic metadata. Cloud accounts and rendered UI were not live-verified for this release.

## 0.8.1

- Focus the constellation on the current music, selected queue/library item or indexed folder, with the first queued song as a fallback. Reopening refocuses the map; changing Artist/Album/Song view preserves the musical selection.
- Keep pending selection while the map builds, without changing playback or the queue.

## 0.8.0

- Add optional MusicBrainz library enrichment from the constellation's **MusicBrainz info** button, **MusicBrainz for this selection**, and **MusicBrainz library info…** in the song-information viewer.
- Look up missing information in a batch, review uncertain recordings with editable artist/title/optional album searches and **Use selected match**, refresh already-saved recording/release IDs, or remove saved information. Completed saves remain when a run is cancelled or paused by a provider error.
- Automatically save only a unique recording with matching artist/title, known durations within three seconds, and matching album when one is known. Ambiguous, partial or truncated results require review; a missing local album does not trigger an arbitrary album choice.
- Keep MusicBrainz details separately in the app's library without rewriting media-file tags. Saved genres, community labels and instrument/performance credits contribute to constellation search and Metadata/Blended connections; local Sound analysis is unchanged.
- Clear stale saved matches when a song's artist/title identity changes, or when its album changes and the match included a selected release. Recording-only matches survive an album change.
- Start online requests only through explicit lookup actions, share a one-request-per-second MusicBrainz limit across the app, and retain source attribution and data-license information. Music files and local paths are not uploaded.

## 0.7.1

- Replace the fixed constellation ring with an animated spring network: stronger similarity links pull music closer, and connections between neighbors reveal related groups.
- Show up to 18 neighbors around the selected music. Drag a name and release it to let the network settle; click without dragging to explore that selection.
- Add **Pause motion** and **Resume motion**. The map starts paused when Windows animation effects are disabled; the library list, related-item buttons and Back navigation also support keyboard exploration.
- Explain that connection strengths measure relevance, not probability, and that displayed distances are approximate because other links and label spacing also affect positions.
- Reuse existing metadata and cached sound analysis for the new layout. No new sound scan is needed to use it, and the audio-analysis algorithm is unchanged.

## 0.7.0

- Explore a Music constellation in a separate window: choose an artist, album or song and follow labeled connections through your indexed music collection.
- Search and page the full music index, filter by genre, explore an artist's albums or songs, and append a whole selection or individual songs to the queue.
- Choose Metadata, Sound or Blended similarity. Optional local analysis samples up to the first 60 seconds of each music file, caches unchanged results, reports progress and failures, and preserves completed work when cancelled.
- Explain metadata and sound relationships, show analyzed song coverage and estimated BPM, and label artist/album sound summaries as aggregates. No online recommendation database or AI service is used.
- Refresh the open constellation after library changes, and rescan configured folders with **Rescan library & rebuild map** when files change outside the app. Sound analysis remains a separate optional action.

## 0.6.0

- Sign in at the plain web remote address using a passphrase chosen in Setup. Remembered browsers stay signed in for 30 days, including across app restarts; QR access links remain available.
- Change or remove the passphrase to revoke remembered browser access. Replacing the access link also revokes old links and remembered browsers.
- Remove individual items from the PC or browser queue using touch-friendly Remove buttons. Saved playlists and media files are unchanged.
- Wrap long song and folder names in the web remote. Phone layouts place artist and album below each song name and keep actions easy to tap.

## 0.5.2

- Keep the selected volume when switching queued tracks, including Next, Previous and automatic advancement. The Windows audio output is recreated before volume and mute settings are applied.
- Retain intentional mute and the selected output during local track changes.

## 0.5.1

- Branded Windows 11 installer, portable distribution and USB transfer kit.
- Public documentation with screenshots, examples, separate user/developer paths and offline guides.
- Portable launcher/data support for carrying a separate library with the application, including updated paths for media inside a moved portable folder.
- Release checksums and packaging scripts.

## 0.5.0

- Reviewed file-tag editing with current/proposed values and individual field selection.
- MusicBrainz music suggestions and optional TMDB movie lookup configured in Setup.
- Verified staged tag writes with a retained original-file backup.
- Metadata entry points in the collection, queue and song-information window.
- Library refresh after tagging preserves item IDs and playlist references.

## 0.4.3

- Playlist creation can start from selected songs, the current queue, or an empty list.
- Opening saved playlists clears an earlier search that could hide their songs.
- Play/Queue playlist controls and replay after clearing the playback queue.
- Saved song counts and clearer playlist destination controls.

## 0.4.2

- Compact directory rows for the added library's folders and files on desktop and web.
- Folder navigation and individual-file queue/play actions.

## Earlier development

- Windows music/video playback, library indexing, search, playlists and output selection.
- DigitalRCS.com branding and persistent Setup preferences.
- Home-network web remote, QR links and independent browser listening/watching.
- Song information, lyrics and sourced song facts.
- Chromecast discovery and explicit single-file sharing for compatible network players.
