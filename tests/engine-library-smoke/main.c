/*
 * Uses the published engine library as an app does: linked through its header. It makes a
 * Correction, causes each status that one thread can cause, and types 1,000 Words.
 *
 * Arguments: the Key Maps of US English (00000409.json) and Russian (00000419.json).
 */
#include <inttypes.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "navpaky_engine.h"

#ifdef _WIN32
#include <windows.h>

static double milliseconds(void) {
  LARGE_INTEGER count, frequency;
  QueryPerformanceCounter(&count);
  QueryPerformanceFrequency(&frequency);
  return 1000.0 * (double)count.QuadPart / (double)frequency.QuadPart;
}
#else
#include <time.h>

static double milliseconds(void) {
  struct timespec time;
  clock_gettime(CLOCK_MONOTONIC, &time);
  return (double)time.tv_sec * 1e3 + (double)time.tv_nsec / 1e6;
}
#endif

#define WORDS 1000
#define LETTERS 6
#define KEY_LIMIT_MS 1.0
#define TRIGGER_KEY_LIMIT_MS 5.0

/* The keys of "ghbdtn", which is no word and reads as a Russian one. */
static const int scan_codes[LETTERS] = {0x22, 0x23, 0x30, 0x20, 0x14, 0x31};

/* That Russian word as the library writes it: JSON escapes, so that this file stays ASCII. */
static const char replacement[] =
    "\"replacement\":\"\\u043F\\u0440\\u0438\\u0432\\u0435\\u0442\"";

static const char start[] =
    "{\"settings\":{\"autoCorrectionEnabled\":true,\"triggerKeys\":[\"space\"],"
    "\"excludedApps\":[],\"skipAfterManualLayoutSwitch\":true,\"sensitivity\":\"balanced\","
    "\"statisticsEnabled\":false,\"analysisLogEnabled\":false,"
    "\"repeatedHotkeyFixesPreviousWord\":false,\"correctSwappedLetters\":false,"
    "\"correctNeighbouringKey\":false,\"correctUkrainianEAndY\":false}}";

static int64_t now = 1000000;
static char message[1 << 16];
static char last_answer[1 << 16];

static void check(int ok, const char *what) {
  if (!ok) {
    printf("FAILED: %s\n", what);
    exit(1);
  }
}

static int32_t send_raw(uint64_t engine, const char *json) {
  uint8_t *answer = (uint8_t *)1;
  int32_t length = -1;
  int32_t status =
      navpaky_engine_handle(engine, (const uint8_t *)json, (int32_t)strlen(json), &answer, &length);
  check((status == NAVPAKY_ENGINE_OK) == (answer != NULL), "an answer comes with status 0 only");
  check(length >= 0 && length < (int32_t)sizeof last_answer, "length of the answer");
  if (answer != NULL) {
    memcpy(last_answer, answer, (size_t)length);
  }

  last_answer[length] = '\0';
  navpaky_engine_free(answer);
  return status;
}

/* `fields` follows the type and the time. */
static void send_event(uint64_t engine, const char *type, const char *fields) {
  now += 50000;
  int length = snprintf(message, sizeof message, "{\"type\":\"%s\",\"time\":%" PRId64 "%s}", type,
                        now, fields);
  check(length > 0 && length < (int)sizeof message, "the message fits");
  check(send_raw(engine, message) == NAVPAKY_ENGINE_OK, type);
}

static double key(uint64_t engine, int scan_code, const char *kind, int held) {
  char fields[256];
  snprintf(fields, sizeof fields,
           ",\"scanCode\":%d,\"kind\":\"%s\",\"shift\":false,\"capsLock\":false,\"altGr\":false,"
           "\"control\":false,\"alt\":false,\"windows\":false,\"focusConfirmed\":true,"
           "\"held\":%s",
           scan_code, kind, held ? "true" : "false");
  double before = milliseconds();
  send_event(engine, "keyDown", fields);
  return milliseconds() - before;
}

/* The file is a layout message but for its first field. */
static void append_layout(char *to, size_t size, const char *name, const char *path) {
  static char file[1 << 15];
  FILE *stream = fopen(path, "rb");
  check(stream != NULL, "the Key Map opens");
  size_t length = fread(file, 1, sizeof file - 1, stream);
  fclose(stream);
  file[length] = '\0';
  char *keys = strstr(file, "\"keys\"");
  check(length < sizeof file - 1 && keys != NULL, "the Key Map is complete");
  size_t used = strlen(to);
  int written = snprintf(to + used, size - used, "{\"id\":\"%s\",\"language\":\"%s\",%s", name,
                         name, keys);
  check(written > 0 && (size_t)written < size - used, "the Key Map fits");
}

static int by_value(const void *left, const void *right) {
  double a = *(const double *)left, b = *(const double *)right;
  return (a > b) - (a < b);
}

/* Prints the median and the slowest, and returns the median. */
static double median(const char *what, double *times, size_t count) {
  qsort(times, count, sizeof *times, by_value);
  printf("%s: median %.3f ms, slowest %.3f ms\n", what, times[count / 2], times[count - 1]);
  return times[count / 2];
}

static void check_statuses(uint64_t engine) {
  uint8_t *answer;
  int32_t length;
  uint64_t none = 1;
  const uint8_t *json = (const uint8_t *)start;
  check(navpaky_engine_create(NULL, 0, &none) == NAVPAKY_ENGINE_INVALID_ARGUMENT && none == 0,
        "create without a message");
  check(navpaky_engine_create(json, 2, NULL) == NAVPAKY_ENGINE_INVALID_ARGUMENT,
        "create without a place for the number");
  check(navpaky_engine_create(json, 2, &none) == NAVPAKY_ENGINE_INVALID_MESSAGE && none == 0,
        "create with half a message");
  check(navpaky_engine_handle(engine, json, -1, &answer, &length)
            == NAVPAKY_ENGINE_INVALID_ARGUMENT,
        "negative length");
  check(navpaky_engine_handle(engine, json, 2, NULL, &length) == NAVPAKY_ENGINE_INVALID_ARGUMENT,
        "no place for the answer");
  check(navpaky_engine_words(engine, &answer, NULL) == NAVPAKY_ENGINE_INVALID_ARGUMENT,
        "no place for the length");
  check(send_raw(engine, "{\"type\":\"unknown\",\"time\":1}") == NAVPAKY_ENGINE_INVALID_MESSAGE,
        "unknown event");
  check(send_raw(0, "{}") == NAVPAKY_ENGINE_UNKNOWN_ENGINE, "engine 0");
  check(navpaky_engine_destroy(UINT64_MAX) == NAVPAKY_ENGINE_UNKNOWN_ENGINE, "unknown engine");
  navpaky_engine_free(NULL);
}

int main(int count, char **arguments) {
  static char layouts[1 << 16];
  static double keys[WORDS * LETTERS], trigger_keys[WORDS];
  uint64_t engine = 0;
  check(count == 3, "two Key Maps as arguments");
  check(navpaky_engine_version() == NAVPAKY_ENGINE_VERSION, "version");

  double begin = milliseconds();
  check(navpaky_engine_create((const uint8_t *)start, (int32_t)strlen(start), &engine)
            == NAVPAKY_ENGINE_OK,
        "create");
  printf("create: %.1f ms\n", milliseconds() - begin);
  check(engine != 0, "number of the engine");

  strcpy(layouts, ",\"layouts\":[");
  append_layout(layouts, sizeof layouts, "en", arguments[1]);
  strcat(layouts, ",");
  append_layout(layouts, sizeof layouts, "ru", arguments[2]);
  strcat(layouts, "]");
  begin = milliseconds();
  send_event(engine, "layoutsInstalledChanged", layouts);
  printf("two Language Profiles: %.1f ms\n", milliseconds() - begin);
  send_event(engine, "focusChanged",
             ",\"app\":\"com.example.editor\",\"isPassword\":false,\"isElevated\":false");

  for (int word = 0; word < WORDS; word++) {
    send_event(engine, "layoutChanged", ",\"layout\":\"en\",\"byUser\":false");
    for (int letter = 0; letter < LETTERS; letter++) {
      keys[word * LETTERS + letter] = key(engine, scan_codes[letter], "character", 0);
      if (word == 0 && letter == 2) {
        check_statuses(engine);
      }
    }

    trigger_keys[word] = key(engine, 0x39, "space", 1);
    check(strstr(last_answer, replacement) != NULL, "the Word is corrected");
    check(strstr(last_answer, "\"erase\":6") != NULL, "six characters to erase");
    send_event(engine, "replacementFinished", ",\"applied\":true");
    check(strstr(last_answer, "{\"type\":\"switchLayout\",\"layout\":\"ru\"}") != NULL,
          "the Layout is switched");
    send_event(engine, "layoutChanged", ",\"layout\":\"ru\",\"byUser\":false");
  }

  printf("first Trigger Key: %.3f ms\n", trigger_keys[0]);
  double key_median = median("keys", keys, WORDS * LETTERS);
  double trigger_key_median = median("Trigger Keys", trigger_keys, WORDS);
  check(key_median < KEY_LIMIT_MS, "a key takes less than 1 ms");
  check(trigger_key_median < TRIGGER_KEY_LIMIT_MS, "a Trigger Key takes less than 5 ms");

  uint8_t *words;
  int32_t length;
  check(navpaky_engine_words(engine, &words, &length) == NAVPAKY_ENGINE_OK, "word lists");
  check(length > 0 && words[0] == '{', "word lists are JSON");
  navpaky_engine_free(words);
  check(navpaky_engine_destroy(engine) == NAVPAKY_ENGINE_OK, "destroy");
  check(send_raw(engine, "{}") == NAVPAKY_ENGINE_UNKNOWN_ENGINE, "use after destroy");
  puts("ok");
  return 0;
}
