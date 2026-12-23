// mode 0: uv raster -> pos(3)+nrm(3)+mask ; mode 1: depth raster in 2D screen coords given (sx,sy,depth) per vertex
#include <stdio.h>
#include <stdlib.h>
#include <math.h>
int main(int argc,char**argv){
  int mode=atoi(argv[1]); int R=atoi(argv[2]); const char*in=argv[3]; const char*out=argv[4];
  FILE*f=fopen(in,"rb"); int nt; fread(&nt,4,1,f);
  int stride = mode==0? (2+3+3):3; // per vertex floats
  float*d=malloc(sizeof(float)*nt*3*stride); fread(d,4,nt*3*stride,f); fclose(f);
  int ch = mode==0?7:1;
  float*o=malloc(sizeof(float)*R*R*ch);
  for(long i=0;i<(long)R*R*ch;i++) o[i]= mode==0?0:1e9f;
  for(int t=0;t<nt;t++){
    float*v=d+t*3*stride;
    float x0=v[0]*R,y0=v[1]*R,x1=v[stride]*R,y1=v[stride+1]*R,x2=v[2*stride]*R,y2=v[2*stride+1]*R;
    float area=(x1-x0)*(y2-y0)-(x2-x0)*(y1-y0); if(fabsf(area)<1e-12f) continue;
    int minx=(int)floorf(fminf(x0,fminf(x1,x2)))-1, maxx=(int)ceilf(fmaxf(x0,fmaxf(x1,x2)))+1;
    int miny=(int)floorf(fminf(y0,fminf(y1,y2)))-1, maxy=(int)ceilf(fmaxf(y0,fmaxf(y1,y2)))+1;
    if(minx<0)minx=0; if(miny<0)miny=0; if(maxx>=R)maxx=R-1; if(maxy>=R)maxy=R-1;
    float pad = mode==0? 0.7f/ (fabsf(area)+1e-9f) * 0 : 0;
    for(int y=miny;y<=maxy;y++) for(int x=minx;x<=maxx;x++){
      float px=x+0.5f,py=y+0.5f;
      float w0=((x1-px)*(y2-py)-(x2-px)*(y1-py))/area;
      float w1=((x2-px)*(y0-py)-(x0-px)*(y2-py))/area;
      float w2=1-w0-w1;
      float e = mode==0? -0.02f : -0.001f; // slight conservative raster in uv
      if(w0<e||w1<e||w2<e) continue;
      long idx=((long)y*R+x)*ch;
      if(mode==0){
        if(o[idx+6]>0 && (w0<0||w1<0||w2<0)) continue;
        for(int c=0;c<6;c++) o[idx+c]=w0*v[2+c]+w1*v[stride+2+c]+w2*v[2*stride+2+c];
        o[idx+6]= (w0>=0&&w1>=0&&w2>=0)?1.f:0.5f;
      } else {
        float z=w0*v[2]+w1*v[stride+2]+w2*v[2*stride+2];
        if(z<o[idx]) o[idx]=z;
      }
    }
  }
  f=fopen(out,"wb"); fwrite(o,4,(long)R*R*ch,f); fclose(f); return 0;
}
