#include "net.h"
#include "config.h"
#include <WiFiNINA.h>
#include <ArduinoJson.h>

#if __has_include("arduino_secrets.h")
#include "arduino_secrets.h"
#else
#error "Copy include/secrets.example.h to include/arduino_secrets.h and fill in your values"
#endif

namespace {
	const String API_BASE = String("/api/v1/devices/") + SECRET_DEVICE_ID;

	String lastHandledId;                        // last command we already showed
	String activeId;                             // command being shown, not yet "completed"
	unsigned long lastPoll = 0;
	unsigned long lastWifiTry = 0;

	// ---- one connection, one request at a time, never waits ----
	WiFiClient client;
	enum class Req { Idle, Waiting };
	enum class Kind { Poll, Report };
	Req reqState = Req::Idle;
	Kind reqKind = Kind::Poll;
	unsigned long reqSentAt = 0;
	String rx;                                   // everything received so far

	// ---- status reports waiting to be sent ----
	struct Pending { String id; const char* status; };
	constexpr int QUEUE_MAX = 4;
	Pending queue[QUEUE_MAX];
	int queueLen = 0;
	unsigned long lastReportTry = 0;

	void tryWifi() {
		Serial.println("Connecting to Wi-Fi...");
		WiFi.begin(SECRET_WIFI_SSID, SECRET_WIFI_PASS);   // blocks a few seconds
		if (WiFi.status() == WL_CONNECTED) {
			Serial.print("Wi-Fi connected, IP ");
			Serial.println(WiFi.localIP());
		} else {
			Serial.println("No Wi-Fi yet. Touch still works; retrying later.");
		}
	}

	void finish(bool closeSocket) {
		if (closeSocket) client.stop();
		reqState = Req::Idle;
	}

	void giveUp(const char* why) {
		Serial.print("Request failed: "); Serial.println(why);
		finish(true);
	}

	bool ensureConnected() {
		return client.connected() || client.connect(SECRET_SERVER_HOST, SECRET_SERVER_PORT);
	}

	void startPoll() {                           // sends the request and returns at once
		if (!ensureConnected()) return;
		client.print(String("GET ") + API_BASE + "/commands/next HTTP/1.1\r\n" +
		             "Host: " + SECRET_SERVER_HOST + "\r\n" +
		             "X-Device-Key: " + SECRET_DEVICE_KEY + "\r\n" +
		             "Connection: keep-alive\r\n\r\n");
		rx = "";
		reqKind = Kind::Poll;
		reqSentAt = millis();
		reqState = Req::Waiting;
	}

	void startReport() {                         // sends the oldest waiting report, returns at once
		if (!ensureConnected()) return;
		Pending p = queue[0];
		for (int i = 1; i < queueLen; i++) queue[i - 1] = queue[i];
		queueLen--;

		String body = "{\"commandId\":\"" + p.id + "\",\"status\":\"" + p.status + "\"}";
		client.print(String("POST ") + API_BASE + "/status HTTP/1.1\r\n" +
		             "Host: " + SECRET_SERVER_HOST + "\r\n" +
		             "X-Device-Key: " + SECRET_DEVICE_KEY + "\r\n" +
		             "Content-Type: application/json\r\n" +
		             "Content-Length: " + String(body.length()) + "\r\n" +
		             "Connection: keep-alive\r\n\r\n" + body);
		rx = "";
		reqKind = Kind::Report;
		reqSentAt = millis();
		reqState = Req::Waiting;
	}

	void queueReport(const String& id, const char* status) {
		if (queueLen < QUEUE_MAX) queue[queueLen++] = { id, status };
	}

	String checkAnswer() {                       // called every loop while Waiting
		while (client.available()) rx += (char)client.read();

		int headerEnd = rx.indexOf("\r\n\r\n");
		if (headerEnd < 0) {                     // headers not complete yet
			if (millis() - reqSentAt > HTTP_TIMEOUT_MS) giveUp("timeout");
			return "";
		}
		int code = rx.substring(9, 12).toInt();  // "HTTP/1.1 204 ..."

		if (reqKind == Kind::Report) {           // we only care that it was delivered
			finish(code != 204);                 // 204 = clean answer, keep the socket
			return "";
		}

		if (code == 204) {                       // nothing waiting
			Serial.print("answer in ms: "); Serial.println(millis() - reqSentAt);
			finish(false);
			return "";
		}
		if (code != 200) {
			if (code == 401) Serial.println("Server rejected the device key");
			finish(true);
			return "";
		}

		String body = rx.substring(headerEnd + 4);
		int a = body.indexOf('{'), b = body.lastIndexOf('}');
		JsonDocument doc;
		if (a < 0 || b < a || deserializeJson(doc, body.substring(a, b + 1))) {
			if (millis() - reqSentAt > HTTP_TIMEOUT_MS) giveUp("bad body");
			return "";                           // body may still be arriving
		}
		finish(true);                            // leftover bytes: start clean next time

		String id = doc["id"].as<String>();
		String emotion = doc["emotion"].as<String>();
		if (id == lastHandledId) return "";
		lastHandledId = id;
		activeId = id;
		queueReport(id, "running");              // sent right after; the face shows first
		return emotion;
	}
}

void netBegin() {
	if (WiFi.status() == WL_NO_MODULE) {
		Serial.println("Wi-Fi module not found");
		return;
	}
	tryWifi();
	lastWifiTry = millis();
}

bool netOnline() {
	return WiFi.status() == WL_CONNECTED;
}

void netReport(const char* status) {
	if (activeId.length() == 0) return;          // nothing from the website is active
	queueReport(activeId, status);
	if (strcmp(status, "completed") == 0) activeId = "";
}

String netPoll() {
	unsigned long now = millis();

	if (!netOnline()) {
		client.stop();
		reqState = Req::Idle;
		queueLen = 0;
		if (now - lastWifiTry >= WIFI_RETRY_MS) {
			lastWifiTry = now;
			tryWifi();
		}
		return "";
	}
	if (reqState == Req::Waiting) return checkAnswer();

	if (queueLen > 0 && now - lastReportTry >= 250) {   // reports go before the next poll
		lastReportTry = now;
		startReport();
		return "";
	}
	if (now - lastPoll < POLL_EVERY_MS) return "";
	lastPoll = now;
	startPoll();
	return "";
}
