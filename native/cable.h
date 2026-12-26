// SPDX-License-Identifier: Apache-2.0
// Resolve a unique render/capture pair. Never use the default for a virtual route.
#pragma once
#include <string.h>
#include <stdio.h>


struct hl_backend { const char *id, *render, *capture; int suffix; };
static const struct hl_backend hl_backends[] = {
#include "backends.inc"
};
struct hl_pair {
    const struct hl_backend *backend;
    unsigned playback, recording;
};
static int hl_matches(const char *name, const char *expected, int suffix) {
    if (!name) return 0;
    if (!strcmp(name,expected)) return 1;
    size_t n=strlen(name), m=strlen(expected);
    if (!suffix || n<=m+3 || name[n-1]!=')' || memcmp(name+n-m-1,expected,m)) return 0;
    // Localized role label, optionally followed by a Windows device ordinal.
    const char *end=name+n-m-1, *p=strrchr(name,'(');
    if (!p || p==name || p[-1]!=' ' || p>=end) return 0;
    ++p;
    if (p==end) return 1;
    const char *start=p;
    while (p<end && *p>='0' && *p<='9') ++p;
    return p>start && end-p==2 && p[0]=='-' && p[1]==' ';
}
struct hl_item {unsigned id; int input; const char *name;};
static struct hl_pair hl_find(const struct hl_backend *b,const struct hl_item *items,unsigned n){
    struct hl_pair pair={b,0,0};
    unsigned counts[2]={0};
    for(unsigned i=0;i<n;i++){
        int in=items[i].input;
        if(hl_matches(items[i].name,in?b->capture:b->render,b->suffix)){
            counts[in]++;
            if(in)pair.recording=items[i].id;else pair.playback=items[i].id;
        }
    }
    if(counts[0]!=1)pair.playback=0;
    if(counts[1]!=1)pair.recording=0;
    return pair;
}
typedef int (*hl_try_fn)(struct hl_pair,void *);
static struct hl_pair hl_select(const char *mode,const struct hl_item *items,unsigned n,hl_try_fn open,void *ctx) {
    for(size_t i=0;i<sizeof(hl_backends)/sizeof(*hl_backends);i++){
        const struct hl_backend *b=&hl_backends[i];
        if(strcmp(mode,"auto") && strcmp(mode,b->id)) continue;
        struct hl_pair p=hl_find(b,items,n);
        if(p.playback && p.recording && open(p,ctx))return p;
    }
    return (struct hl_pair){0};
}
