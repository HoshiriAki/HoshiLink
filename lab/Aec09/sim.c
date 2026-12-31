#include <stdint.h>
#include <time.h>
#include <stdio.h>
#include <stdarg.h>
static int64_t ec_us(void){struct timespec t;clock_gettime(CLOCK_MONOTONIC,&t);return t.tv_sec*1000000+t.tv_nsec/1000;}
static int64_t GetTickCount64(void){return ec_us()/1000;}
static void hl_line(const char* fmt,...){}
#include "echo.h"
extern void* hl_create(void);
extern void hl_free(void*);
extern int hl_process(void*,const int16_t*,int16_t*,int,int,double*);
int process(void* ptr,int16_t *mic,long long now,double* state){
 ec.header=ptr;ec.create=hl_create;ec.destroy=hl_free;ec.process=hl_process;
 int s=ec_step(mic,now);
 state[0]=ec.delay;state[1]=ec.stats[0];state[2]=ec.stats[2];state[3]=ec.changes;
 return s;
}
