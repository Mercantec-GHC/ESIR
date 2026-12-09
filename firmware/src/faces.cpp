#include "faces.h"
#include "hardware.h"

namespace {
	// Convert normal RGB to the display's 16-bit colour format
	constexpr uint16_t rgb565(uint8_t r, uint8_t g, uint8_t b) {
		return ((r & 0xF8) << 8) | ((g & 0xFC) << 3) | (b >> 3);
	}

	// Colours from the website: black face, mint features, pink hearts
	constexpr uint16_t BG    = rgb565(0, 0, 0);
	constexpr uint16_t MINT  = rgb565(126, 217, 200);
	constexpr uint16_t PINK  = rgb565(240, 150, 170);
	constexpr uint16_t WHITE = rgb565(255, 255, 255);
	constexpr uint16_t GOLD  = rgb565(255, 205, 70);

	constexpr int CX = 120;        // centre of the display
	constexpr int EYE_Y = 100;
	constexpr int EYE_DX = 45;     // distance from the centre to each eye
	constexpr int MOUTH_Y = 165;
	constexpr int LEFT_EYE_X = CX - EYE_DX;
	constexpr int RIGHT_EYE_X = CX + EYE_DX;

	auto& d = carrier.display;

	// --- eyes ---
	void pillEye(int x, int height) {            // normal open eye
		d.fillRoundRect(x - 12, EYE_Y - height / 2, 24, height, 12, MINT);
	}
	void happyEye(int x) {                        // closed "^" eye
		d.fillCircle(x, EYE_Y, 22, MINT);
		d.fillCircle(x, EYE_Y + 10, 22, BG);
	}
	void relaxedEye(int x) {                      // closed, relaxed eye (upside-down arc)
		d.fillCircle(x, EYE_Y - 10, 18, MINT);
		d.fillCircle(x, EYE_Y - 18, 18, BG);
	}
	void roundEye(int x, int r) {
		d.fillCircle(x, EYE_Y, r, MINT);
	}
	void dizzyEye(int x) {                        // a swirl: rings inside rings
		d.fillCircle(x, EYE_Y, 22, MINT);
		d.fillCircle(x, EYE_Y, 16, BG);
		d.fillCircle(x, EYE_Y, 10, MINT);
		d.fillCircle(x, EYE_Y, 4, BG);
	}
	void heart(int x, int y, int r, uint16_t colour) {
		d.fillCircle(x - r, y, r, colour);
		d.fillCircle(x + r, y, r, colour);
		d.fillTriangle(x - 2 * r, y + r / 3, x + 2 * r, y + r / 3, x, y + 2 * r + r / 2, colour);
	}

	// --- mouths ---
	void smile() {
		d.fillCircle(CX, MOUTH_Y - 15, 30, MINT);
		d.fillCircle(CX, MOUTH_Y - 25, 30, BG);
	}
	void frown() {
		d.fillCircle(CX, MOUTH_Y + 25, 30, MINT);
		d.fillCircle(CX, MOUTH_Y + 35, 30, BG);
	}
	void flatMouth(int width) {
		d.fillRoundRect(CX - width / 2, MOUTH_Y - 4, width, 8, 4, MINT);
	}
	void oMouth() {
		d.fillCircle(CX, MOUTH_Y, 14, MINT);
		d.fillCircle(CX, MOUTH_Y, 8, BG);
	}
	void cheeks() {
		d.fillCircle(CX - 70, 135, 10, PINK);
		d.fillCircle(CX + 70, 135, 10, PINK);
	}

	void centredText(const char* text, int y, uint16_t colour = WHITE) {   // size 2, centred on the display
		d.setTextColor(colour);
		d.setTextSize(2);                         // 12 px per character
		d.setCursor(CX - int(strlen(text)) * 6, y);   // half the text width = 6 px per character
		d.print(text);
	}

	int lastMouthR = -1;   // remembers the last size so we only redraw when it changes
	GFXcanvas16 mouthCanvas(48, 48);   // off-screen 48x48 picture, about 4.6 KB of RAM
}

void drawFace(Face face) {
	d.fillScreen(BG);

	switch (face) {
		case Face::Neutral:
			smile();
			pillEye(LEFT_EYE_X, 48); pillEye(RIGHT_EYE_X, 48);
			break;
		case Face::Happy:
			smile(); cheeks();
			happyEye(LEFT_EYE_X); happyEye(RIGHT_EYE_X);
			break;
		case Face::Love:
			smile(); cheeks();
			heart(LEFT_EYE_X, EYE_Y - 8, 12, PINK); heart(RIGHT_EYE_X, EYE_Y - 8, 12, PINK);
			break;
		case Face::Sad:
			frown();
			pillEye(LEFT_EYE_X, 40); pillEye(RIGHT_EYE_X, 40);
			// cut the outer top corners so the eyes droop
			d.fillTriangle(LEFT_EYE_X - 14, EYE_Y - 22, LEFT_EYE_X + 14, EYE_Y - 22, LEFT_EYE_X - 14, EYE_Y, BG);
			d.fillTriangle(RIGHT_EYE_X - 14, EYE_Y - 22, RIGHT_EYE_X + 14, EYE_Y - 22, RIGHT_EYE_X + 14, EYE_Y, BG);
			break;
		case Face::Angry:
			flatMouth(36);
			pillEye(LEFT_EYE_X, 40); pillEye(RIGHT_EYE_X, 40);
			// cut the inner top corners so the eyes slant
			d.fillTriangle(LEFT_EYE_X - 14, EYE_Y - 22, LEFT_EYE_X + 14, EYE_Y - 22, LEFT_EYE_X + 14, EYE_Y, BG);
			d.fillTriangle(RIGHT_EYE_X - 14, EYE_Y - 22, RIGHT_EYE_X + 14, EYE_Y - 22, RIGHT_EYE_X - 14, EYE_Y, BG);
			break;
		case Face::Stressed:
			oMouth();
			roundEye(LEFT_EYE_X, 16); roundEye(RIGHT_EYE_X, 16);
			break;
		case Face::Tired:
			flatMouth(30);
			d.fillRoundRect(LEFT_EYE_X - 16, EYE_Y - 4, 32, 8, 4, MINT);
			d.fillRoundRect(RIGHT_EYE_X - 16, EYE_Y - 4, 32, 8, 4, MINT);
			d.setTextColor(MINT); d.setTextSize(3);
			d.setCursor(RIGHT_EYE_X + 20, EYE_Y - 50); d.print("z");
			break;
		case Face::Bored:
			flatMouth(30);
			pillEye(LEFT_EYE_X + 12, 40); pillEye(RIGHT_EYE_X + 12, 40);   // looking to the side
			break;
		case Face::Calm:
			smile();
			relaxedEye(LEFT_EYE_X); relaxedEye(RIGHT_EYE_X);
			break;
		case Face::Surprised:
			oMouth();
			roundEye(LEFT_EYE_X, 20); roundEye(RIGHT_EYE_X, 20);
			break;
		case Face::Sleep:
			flatMouth(20);
			relaxedEye(LEFT_EYE_X); relaxedEye(RIGHT_EYE_X);          // closed eyes
			break;
		case Face::Dizzy:
			oMouth();
			dizzyEye(LEFT_EYE_X); dizzyEye(RIGHT_EYE_X);
			break;
		case Face::Silly:
			smile();
			d.fillRoundRect(CX - 2, MOUTH_Y + 6, 24, 30, 10, PINK);   // tongue sticking out
			roundEye(LEFT_EYE_X, 22);                                 // one big eye...
			happyEye(RIGHT_EYE_X);                                    // ...and one wink
			break;
	}
}

void drawCaption(const char* text) {
	d.fillRect(40, 190, 160, 24, BG);              // clear the old caption
	d.setTextColor(WHITE);
	d.setTextSize(2);                              // 12 px per character
	int width = strlen(text) * 12;
	d.setCursor(CX - width / 2, 195);
	d.print(text);
}

Face faceForEmotion(const String& emotion) {
	if (emotion == "happy")    return Face::Happy;
	if (emotion == "sad")      return Face::Sad;
	if (emotion == "stressed") return Face::Stressed;
	if (emotion == "angry")    return Face::Angry;
	if (emotion == "tired")    return Face::Tired;
	if (emotion == "bored")    return Face::Bored;
	return Face::Neutral;
}
void drawNeutralEyes(bool open) {
	// Clear only the eye areas, so the mouth doesn't flicker
	d.fillRect(LEFT_EYE_X - 20, EYE_Y - 30, 40, 60, BG);
	d.fillRect(RIGHT_EYE_X - 20, EYE_Y - 30, 40, 60, BG);
	if (open) {
		pillEye(LEFT_EYE_X, 48); pillEye(RIGHT_EYE_X, 48);
	} else {
		d.fillRoundRect(LEFT_EYE_X - 16, EYE_Y - 4, 32, 8, 4, MINT);
		d.fillRoundRect(RIGHT_EYE_X - 16, EYE_Y - 4, 32, 8, 4, MINT);
	}
}

void drawBreathingFace() {
	d.fillScreen(BG);
	relaxedEye(LEFT_EYE_X);
	relaxedEye(RIGHT_EYE_X);
	lastMouthR = -1;                            // force the mouth to be drawn next time
}

void drawBreathMouth(float level) {
	int r = 6 + int(level * 16);                // 6 ... 22 px
	if (r == lastMouthR) return;                // same size: nothing to do
	lastMouthR = r;

	mouthCanvas.fillScreen(BG);                 // 1. draw in memory first...
	mouthCanvas.fillCircle(24, 24, r, MINT);    //    (24, 24) = centre of the 48x48 canvas
	d.drawRGBBitmap(CX - 24, MOUTH_Y - 24, mouthCanvas.getBuffer(), 48, 48);   // 2. ...then send it in one go
}

void drawCountdown(int number) {
	d.fillScreen(BG);
	d.setTextColor(MINT);
	d.setTextSize(8);                           // 48 x 64 px per digit
	d.setCursor(CX - 24, 88);
	d.print(number);
	centredText("Get ready", 165);              // line 1
	centredText("to breathe in", 187);
}

static void drawCard(const char* text, bool compliment) {
	d.fillScreen(BG);
	uint16_t textColour = compliment ? GOLD : WHITE;
	if (compliment) {                    // a six-pointed star: two triangles
		d.fillTriangle(CX, 20, CX - 19, 52, CX + 19, 52, GOLD);
		d.fillTriangle(CX, 60, CX - 19, 28, CX + 19, 28, GOLD);
	} else {
		heart(CX, 40, 10, PINK);
	}

	char line[14] = "";                  // 13 characters + the end marker
	int len = 0;                         // characters on the current line
	int y = 90;                          // top of the current line
	const char* p = text;

	while (*p) {
		const char* end = p;             // find the end of the next word
		while (*end && *end != ' ') end++;
		int wordLen = end - p;

		int needed = (len == 0) ? wordLen : len + 1 + wordLen;   // +1 for the space
		if (needed > 13 && len > 0) {    // word doesn't fit: print this line, start a new one
			centredText(line, y, textColour);
			y += 26;
			len = 0;
		}
		if (len > 0) line[len++] = ' ';
		for (const char* c = p; c < end && len < 13; c++) line[len++] = *c;   // cuts words longer than 13
		line[len] = '\0';

		p = end;
		while (*p == ' ') p++;           // skip the spaces
	}
	if (len > 0) centredText(line, y, textColour);   // print the last line
}

void drawMessageCard(const char* text) { drawCard(text, false); }
void drawComplimentCard(const char* text) { drawCard(text, true); }

void drawCountNumber(int number, const char* caption) {
	d.fillScreen(BG);
	d.setTextColor(MINT);
	d.setTextSize(8);                           // 48 x 64 px per digit
	int digits = (number >= 10) ? 2 : 1;
	d.setCursor(CX - digits * 24, 70);          // centre: half of the total width
	d.print(number);
	centredText(caption, 160);
}

void drawSleepZ(int stage) {
	d.fillRect(160, 28, 52, 66, BG);                // clear the corner where the z's float
	const int xs[3]    = { 166, 178, 188 };         // each one a little higher and to the right
	const int ys[3]    = { 78, 56, 32 };
	const int sizes[3] = { 2, 3, 3 };
	const uint16_t cols[3] = { rgb565(60, 100, 95), rgb565(85, 140, 130), rgb565(110, 175, 165) };   // dim mint
	for (int i = 0; i < stage && i < 3; i++) {
		d.setTextColor(cols[i]);
		d.setTextSize(sizes[i]);
		d.setCursor(xs[i], ys[i]);
		d.print(i == 0 ? "z" : "Z");
	}
}
