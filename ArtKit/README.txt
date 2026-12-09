Procreate kit
1. AirDrop/copy the *_canvas.png files and Overgrowth.swatches to your iPad.
2. In Procreate: Photos/Files > import the canvas. Each square is 1 game pixel (16 px). Faded green is the current art to trace.
3. Canvas > Drawing Guide > Edit > set Grid size 16. Use a hard brush with Streamline 0, size 16 or less, no smoothing. Pixel-snap is not automatic, so draw one square at a time. Turn Drawing Assist on if you want less drift.
4. Make a new layer on top, draw with the 3 colours only (import Overgrowth.swatches, or tap the colours in Palette.png). Hide the canvas layer when done.
5. Export as PNG, keep the file name (Moss_Top_1_canvas.png is fine).
6. On the PC, run: python ArtKit/finish.py Moss_Top_1_canvas.png
   It shrinks it back to the exact size, snaps each pixel to the 3 greens and drops it in Assets/_Project/Art/Greening.
