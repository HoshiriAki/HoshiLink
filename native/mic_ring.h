// W12 private WaveRT feed. Shared with the deterministic simulator.
#pragma once
#define HL_FEED_GUID {0x7820d85d,0x3f13,0x44c9,{0xa9,0xdf,0xd8,0x78,0x1d,0x78,0x85,0x90}}
#define HL_ABI 0x484c1202u
#define HL_QUANTUM 240u
#define HL_DEPTH 960u
struct hl_packet { unsigned abi,frames,release; short pcm[HL_QUANTUM]; };
struct hl_report { unsigned abi,queued,missing,dropped,consumed,active; };
static inline unsigned feed_batches(unsigned queued,int active){
    return active?(queued>=480?0:queued>=240?1:2):1;
}
struct hl_ring {
    short data[HL_DEPTH];
    unsigned head,count,missing,dropped,consumed;
    unsigned long long last,readAt;
};
static inline void feed_clear(struct hl_ring *r){
    r->head=r->count=0;r->last=0;
    for(unsigned i=0;i<HL_DEPTH;i++)r->data[i]=0;
}
static inline void feed_expire(struct hl_ring *r,unsigned long long now){
    if(r->count && now-r->last>=30)feed_clear(r);
}
static inline int feed_write(struct hl_ring *r,const struct hl_packet *p,unsigned long long now){
    if(p->abi!=HL_ABI||p->frames>HL_QUANTUM||p->release>1||(p->release&&p->frames))return 0;
    if(!p->frames){feed_clear(r);return 1;}
    feed_expire(r,now);
    unsigned excess=r->count+p->frames;
    if(excess>HL_DEPTH){
        excess-=HL_DEPTH;r->dropped+=excess;r->head=(r->head+excess)%HL_DEPTH;r->count-=excess;
    }
    for(unsigned i=0;i<p->frames;i++)r->data[(r->head+r->count+i)%HL_DEPTH]=p->pcm[i];
    r->count+=p->frames;r->last=now;return 1;
}
static inline void feed_read(struct hl_ring *r,short *out,unsigned frames,unsigned long long now){
    feed_expire(r,now);r->readAt=now;r->consumed+=frames;
    unsigned n=frames<r->count?frames:r->count;
    for(unsigned i=0;i<n;i++)out[i]=r->data[(r->head+i)%HL_DEPTH];
    for(unsigned i=n;i<frames;i++)out[i]=0;
    r->missing+=frames-n;r->count-=n;r->head=(r->head+n)%HL_DEPTH;
}
