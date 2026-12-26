// SPDX-License-Identifier: Apache-2.0
#pragma once
#include <stdint.h>
int hl_start(const char *mode,unsigned ms);
int hl_submit(const int16_t *data,unsigned frames,uint64_t *silence,uint64_t *skipped,
              int *period,int *adjust);
void hl_stop(void);
int hl_probe(void);
int hl_check(const char *mode);
