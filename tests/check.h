// SPDX-License-Identifier: Apache-2.0
#pragma once
#include <stdio.h>
#include <stdlib.h>
// Optimized Zig builds may set NDEBUG. Every test expression must run.
#define HL_CHECK(expr) do { if (!(expr)) { \
    fprintf(stderr,"FAIL %s:%d %s\n", __FILE__, __LINE__, #expr); \
    exit(EXIT_FAILURE); \
} } while (0)
