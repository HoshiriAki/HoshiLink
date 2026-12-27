// SPDX-License-Identifier: Apache-2.0
package link.hoshi;
import java.io.IOException;

// Keep short reads across polls and account for gaps between scheduling opportunities.
abstract class PcmPull {
    long empty,misses,previousPoll;
    boolean fallback;
    abstract long nanos();
    abstract void pause();
    abstract int receive(byte[] buf,int at,int size,boolean poll);
    final int collect(byte[] buf,int size,boolean poll,int unsupported)throws IOException{
        int at=0;
        long begin=nanos();
        poll&=!fallback;
        do{
            long now=nanos();
            if(poll&&previousPoll!=0&&now-previousPoll>120000000L)misses++;
            previousPoll=poll?now:0;
            int n=receive(buf,at,size-at,poll);
            if(poll&&n==unsupported){fallback=true;poll=false;continue;}
            if(n<0||n>size-at||n%4!=0||(!poll&&n==0))throw new IOException("PCM read "+n);
            if(n==0){
                if(now-begin>1500000000L)throw new IOException("PCM stall");
                empty++;pause();
            }
            at+=n;
        }while(at<size);
        return at;
    }
}
