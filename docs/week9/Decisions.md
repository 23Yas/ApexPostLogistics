Week 9 decisions

All measurements below are from my own phone. Where a value is written as [FILL: ...], I have not measured it yet and must do so before submitting.

D1 - Barcode library

Options I considered: ZXing.Net.Maui.Controls, or BarcodeScanning.Native.Maui with QRCoder for labels.

I ran a separate test build (a small benchmark screen I made for this comparison, not part of the Branch app on my branch) on my motorola edge 60 fusion (Android 15). It scans the same label, 3 times per library, and records the time to decode.

Measure	ZXing	BarcodeScanning.Native
Label on laptop screen, try 1 / 2 / 3	0.33 s / 0.33 s / 0.33 s	0.58 s / 0.35 s / 0.36 s
Label on paper, try 1 / 2 / 3	[FILL: x s / x s / x s]	[FILL: x s / x s / x s]
Windows support	[FILL]	[FILL]

On screen, ZXing was a little faster: it averaged 0.33 s, against 0.43 s for Native (the Native median was 0.36 s). The ZXing times came out identical three times. I think that comes from how often the scanner checks camera frames, not from real decode speed, so I would not claim it is exactly that fast.

In the real app I also scanned a QR code and a Code 128 barcode of APX-12345678 from my laptop screen on my Realme 9 Pro. Both read correctly. The QR scans took 3,020 ms and 3,835 ms and the Code 128 scan took 4,755 ms. Those times include the seconds I spent moving the label into view, so they are not a clean speed test.

My choice: I use ZXing.Net.Maui.Controls. One package does both the scanning and the label generation (QR and Code 128), and it decoded as fast as the other library on my screen tests. On Windows the camera view is not created, so the scanner switches to manual entry.

Trade-off I accepted: I depend on one package for everything, and ZXing has no live camera scanning on Windows.

One thing I would change with more time: I would repeat the paper test in different lighting and measure the real decode time without my own hand movement.

Evidence: the benchmark screenshot (docs/week9/d1-benchmark.png).

D2 - Parcel photo size

Options I considered: keep the full photo from the camera, or reduce its size when saving.

Capture	Stored size
Intake photo, saved as captured	3,470,172 bytes (about 3.5 MB)

The app stores the photo exactly as the camera gives it, with no resizing or compression. The handwritten label was clearly readable.

Photos are saved in AppDataDirectory/intake-photos/. Retake replaces the draft photo and Remove clears it from the draft. An old photo file is only removed when the app data is cleared, so there is no automatic clean-up.

My choice: I store the full-resolution photo. It is the simplest option and keeps all the detail for checking damage.

Trade-off I accepted: each intake uses about 3.5 MB of phone storage.

One thing I would change with more time: I would reduce the photo size when saving and delete photos of old intakes automatically.

Evidence: uc2-android-retake-after.png, uc2-android-draft-photo-removed.png.

D3 - GPS accuracy

Options I considered: Medium or High accuracy, and whether to use the last known location.

I tested Medium and High on my Realme 9 Pro, 3 times each indoors and outdoors. All 12 requests returned a fix. The table shows the medians of the 3 tries.

Location	Mode	Median time	Median reported accuracy
Indoors	Medium	73 ms	49 m
Indoors	High	63 ms	69 m
Outdoors	Medium	52 ms	100 m
Outdoors	High	2,218 ms	5 m

Outdoors, High took about two seconds and was far more accurate (5 m against 100 m). Indoors, High was no better than Medium in my run. Most fix times were very short, so some requests may have reused a recent location. I should test again with longer gaps between requests.

My choice: the app uses Medium accuracy with a 15 second timeout, and it never uses the last known location, so every saved position is a fresh fix.

Trade-off I accepted: Medium is quick but can be less accurate outdoors, which matters for proof of receipt.

One thing I would change with more time: I would use High accuracy only for "Mark received here" and show the reported accuracy before saving.

Evidence: d1-d3-readings.md and the intake screenshot with coordinates.

D4 - Camera and location permissions

Options I considered: ask for both permissions when the app starts, or only when a feature needs them.

Permission	When the app asks	Refuse once	Refuse permanently
Camera	When the scanner opens or on the first photo	Manual entry is offered, plus an Open settings action	Same message, and Open settings opens the Android app settings
Location	On "Mark received here" and when the branch finder loads	With location off, no coordinates are shown and Save stays disabled	Restriction message and Open settings

After I restored access, the camera preview started, and location returned a fix in 83 ms with 100 m reported accuracy.

My choice: I ask at the moment of use and always leave manual tracking available.

Trade-off I accepted: the user needs one extra step after a refusal, but I do not ask for anything before it is needed.

One thing I would change with more time: I would show the current permission state next to each action.

Evidence: uc1-android-light-camera-denied.png, uc2-android-dark-location-disabled.png, permissions-android-camera-denial-retry.png, permissions-android-location-denial-retry.png.

D5 - CSV import on errors

Options I considered: stop at the first invalid row, or skip invalid rows and continue.

Question	My answer
Continue or stop on an invalid row?	Continue. Invalid rows are filtered in the preview and never sent to the API.
Duplicate / 409	Shown against its row as "Duplicate (409)". The import carries on.
Maximum rows	200 (MaxRows)
Result with my sample file	The preview found 7 valid and 5 invalid rows. The live run created 6 shipments and returned HTTP 409 for the existing APX-90000001.

In a separate run I pressed Cancel during the import. The import stopped and the app reported zero created and zero failed. The invalid rows were filtered locally, so this test did not show an HTTP 400.

My choice: preview first, then import valid rows one at a time.

Trade-off I accepted: one at a time is slower than a parallel import, but each result is easy to follow and Cancel has a clear stopping point.

One thing I would change with more time: after a cancel, I would check the row that was being sent against the server before retrying it.

Evidence: uc5-android-preview.png, uc5-android-import-http409.png, uc5-android-import-cancelled.png.

D6 - Pass the object or pass an ID

Options I considered: always pass an ID and reload, or pass whole objects.

Navigation	What I pass	Why
bag-summary	The DispatchBag object	A bag only exists in memory, so it cannot be reloaded from the API.
shipment-details, shipment-edit, label, intake, new shipment	The tracking number	It is small, and the page loads fresh data from the API.
Scanner back to the caller	The scanned value, returned with GoToAsync("..")	The caller decides what to do with it.

My choice: I pass an object only when the data cannot come from the API (the bag), and an ID everywhere else.

Trade-off I accepted: the bag is lost if the app process ends, but shipment data is always fresh.

One thing I would change with more time: I would save a bag draft so it survives a restart.

Evidence: uc1-android-dark-unknown-prefilled.png, uc3-android-light-closed-summary.png.

D7 - Dispatch bag rules

Options I considered: reject or flag unknown numbers, and a fixed or adjustable limit.

Rule	My decision
Default limit	20, and I can change it in Settings (1 to 200)
At the limit	The next valid number is blocked and the bag is marked full
Unknown tracking number	Checked against the API and rejected
Duplicate	Rejected with a message, a vibration and a duplicate counter

In my test, three shipments were added, one repeat was rejected and one unknown number was rejected. With the limit set to 5, the app kept 5 shipments and blocked the next one. I put the limit back to 20 afterwards.

My choice: strict rejection of duplicates and unknown numbers, with the counts always visible.

Trade-off I accepted: the API check takes a moment per scan, but bad parcels never get into a bag.

One thing I would change with more time: I would show a warning when the bag is nearly full.

Evidence: uc3-android-light-grouped-and-rejections.png, uc3-android-dark-five-item-limit.png.

D8 - Windows fallback

Options I considered: hide the device features on Windows, or keep each one working as far as possible.

Feature	What happens on Windows	Why
Scanner	Only manual entry is shown	The ZXing camera view works on Android and iOS only.
Photo	The file picker is used and stored a 967-byte test image	There is no camera viewfinder to rely on.
GPS	A High request returned a fix in 305 ms with 212 m accuracy, and the app shows a message when no fix is available	A laptop location is much less precise.
Label, CSV import, daily report	All work. Both label images decoded to APX-12345678. CSV import created 1 shipment, reported 1 409 and excluded 1 invalid row. The report had 1 intake row with GPS and photo.	These use managed drawing and cross-platform file pickers.

My choice: degrade gracefully and never crash, and keep everything that does not need a camera fully working.

Trade-off I accepted: counter work continues on a laptop, but it takes extra steps without a live camera scan.

One thing I would change with more time: I would check the wording of the message on a laptop with location turned off.
