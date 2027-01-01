/*
 * The engine of Navpaky as a C library. docs/engine-library.md describes the JSON messages and
 * the rules for hosts.
 *
 * - Text is UTF-8 and has no terminating zero; every length is in bytes.
 * - Call an engine from one thread at a time, and never from a keyboard callback: a call can load
 *   Language Profiles, which takes tens of milliseconds.
 * - The library copies what it reads before a call returns.
 * - The library stays loaded until the process ends.
 */
#ifndef NAVPAKY_ENGINE_H
#define NAVPAKY_ENGINE_H

#include <stdint.h>

#ifdef __cplusplus
extern "C" {
#endif

/* The interface that this header describes; compare it with navpaky_engine_version() at start. */
#define NAVPAKY_ENGINE_VERSION 1

/* The call did what it was asked. */
#define NAVPAKY_ENGINE_OK 0
/* A pointer is null or a length is negative. */
#define NAVPAKY_ENGINE_INVALID_ARGUMENT 1
/* The JSON or its content is not valid; the engine is as before. */
#define NAVPAKY_ENGINE_INVALID_MESSAGE 2
/* The engine was destroyed or never created. */
#define NAVPAKY_ENGINE_UNKNOWN_ENGINE 3
/* Another call is running for this engine, which is as before. */
#define NAVPAKY_ENGINE_BUSY 4
/* The engine failed, now or earlier: destroy it and create a new one. */
#define NAVPAKY_ENGINE_FAILED 5

/* Returns the version of the interface that the library has. */
int32_t navpaky_engine_version(void);

/* Creates an engine from a start message. `engine` gets its number, which is never 0 and never
 * used again, or 0 when the call fails. */
int32_t navpaky_engine_create(const uint8_t *json, int32_t length, uint64_t *engine);

/* Handles one event. `answer` gets the actions to carry out and the engine's state. Release it
 * with navpaky_engine_free. It is null when the call fails. */
int32_t navpaky_engine_handle(uint64_t engine, const uint8_t *json, int32_t length,
                              uint8_t **answer, int32_t *answer_length);

/* Gives the Protected Words and the Learned Words, in the form the start message takes. */
int32_t navpaky_engine_words(uint64_t engine, uint8_t **answer, int32_t *answer_length);

/* Releases an answer; null is allowed. */
void navpaky_engine_free(uint8_t *answer);

/* Forgets an engine, unless another call is running for it. */
int32_t navpaky_engine_destroy(uint64_t engine);

#ifdef __cplusplus
}
#endif

#endif
