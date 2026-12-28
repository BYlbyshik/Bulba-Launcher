package dev.bylbyshik.bulba;

import android.content.Context;
import android.graphics.*;

import android.view.View;

import java.util.Random;

/** Static canvas covers. All geometry and shaders are built when the tile changes size. */
final class Art extends View {
    private final String kind;
    private final boolean banner;
    private final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Picture art=new Picture();
    Art(Context context,String kind,boolean banner) {
        super(context);
        this.kind=kind;this.banner=banner;
        setImportantForAccessibility(IMPORTANT_FOR_ACCESSIBILITY_NO);
    }
    private void color(int c){p.setShader(null);p.setColor(c);p.setStyle(Paint.Style.FILL);}
    private void line(int c,float w){color(c);p.setStrokeWidth(w);p.setStrokeCap(Paint.Cap.ROUND);p.setStyle(Paint.Style.STROKE);}
    private void gradient(int a,int b,float w,float h){
        color(Color.WHITE);
        p.setShader(new LinearGradient(0,0,w,h,a,b,Shader.TileMode.CLAMP));
    }
    @Override protected void onSizeChanged(int w,int h,int oldW,int oldH){
        if(w==0||h==0)return;
        Canvas c=art.beginRecording(w,h);
        float s=h/120f;
        c.scale(s,s);
        float wide=w/s;
        switch(kind){
            case "aura":aura(c,wide);break;
            case "im":imLauncher(c,wide);break;
            case "noxis":noxis(c,wide);break;
            case "boxes":boxes(c,wide);break;
            case "sigil":sigil(c,wide);break;
            case "bulba":potato(c,wide);break;
            default:orbit(c,wide);
        }
        art.endRecording();
    }
    @Override protected void onDraw(Canvas c) {c.drawPicture(art);}
    private void stars(Canvas c,float wide,int n) {
        Random random=new Random(9283);
        for(int i=0;i<n;i++){
            float x=random.nextFloat()*wide,y=random.nextFloat()*120;
            if(i%11==0){
                line(0x99FFFFFF,.65f);
                c.drawLine(x-1.6f,y,x+1.6f,y,p);c.drawLine(x,y-2.5f,x,y+2.5f,p);
            }else{
                color(0xA6FFFFFF);
                c.drawCircle(x,y,.2f+.55f*random.nextFloat(),p);
            }
        }
    }
    private void orbit(Canvas c,float wide) {
        gradient(0xff362955,0xff7963C1,wide,120);c.drawRect(0,0,wide,120,p);
        stars(c,wide,54);
        float x=banner?wide*.8f:wide*.5f;
        c.save();c.translate(x,59);c.rotate(-24);
        float zoom=banner?Math.min(1.13f,wide/204):1f;
        c.scale(zoom,zoom);
        color(Color.WHITE);
        p.setShader(new RadialGradient(0,0,79,0xCCDBADFF,0x00A28FFF,Shader.TileMode.CLAMP));c.drawCircle(0,0,79,p);
        line(0x48F5E9FF,.7f);c.drawOval(-77,-30,77,30,p);
        line(0x88FFFAFF,1.2f);c.drawOval(-62,-20,62,20,p);
        color(Color.WHITE);
        p.setShader(new RadialGradient(-6,-25,64,new int[]{0xfffff8dd,0xffe6beff,0xffa990ff,0xff5447ae,0xff30255d},
                new float[]{0,.25f,.53f,.82f,1}, Shader.TileMode.CLAMP));
        c.drawCircle(0,0,37,p);
        line(0x99F8E8FF,.75f);c.drawCircle(0,0,37,p);
        line(0xFFF9E6FF,2);c.drawArc(-62,-20,62,20,0,180,false,p);
        color(0xffFFD179);c.drawCircle(-51,11,3.8f,p);
        gradient(0xffffefb8,0xffcc773e,-10,7);c.drawCircle(-26,-47,6.6f,p);
        color(0xffFFF4B1);c.drawCircle(23,46,2,p);
        c.restore();
        if(banner){gradient(0xff2e254a,0x002e254a,wide*.75f,0);c.drawRect(0,0,wide,120,p);}
    }
    private void imLauncher(Canvas c,float wide){
        gradient(0xff092c2b,0xff086453,wide,120);c.drawRect(0,0,wide,120,p);
        stars(c,wide,(int)(wide*.24f));
        float x=banner?wide-84:wide/2;
        c.save();c.translate(x,60);
        color(Color.WHITE);
        p.setShader(new RadialGradient(0,0,100,0xCC0CDDA2,0x00012E28,Shader.TileMode.CLAMP));
        c.drawCircle(0,0,100,p);
        for(int i=1;i<=3;i++){
            float w=48+i*19;
            line(0x5465FFC7,.85f);c.drawPath(polygon(0,-w*.58f,w,0,0,w*.58f,-w,0),p);
        }
        crystal(c,-58,17,.29f);crystal(c,54,-22,.36f);crystal(c,0,0,1);
        c.restore();
        if(banner){gradient(0xff0a2826,0x000a2826,wide*.85f,0);c.drawRect(0,0,wide,120,p);}
    }
    private void crystal(Canvas c,float x,float y,float scale){
        c.save();c.translate(x,y);c.scale(scale,scale);
        color(0xffb6ffda);c.drawPath(polygon(0,-44,-34,0,0,-12),p);
        color(0xff59ffc2);c.drawPath(polygon(0,-44,34,0,0,-12),p);
        color(0xff00c781);c.drawPath(polygon(-34,0,0,-12,0,44),p);
        color(0xff008c69);c.drawPath(polygon(34,0,0,-12,0,44),p);
        c.restore();
    }
    private void noxis(Canvas c,float wide){
        gradient(0xff171532,0xff12122B,wide,120);c.drawRect(0,0,wide,120,p);
        stars(c,wide,(int)(wide*.34f));
        c.save();c.translate(wide*(banner?.8f:.5f),60);c.rotate(-24);
        color(Color.WHITE);
        p.setShader(new RadialGradient(0,0,144,new int[]{0xff6457FB,0xff392D98,0x00182078},
                new float[]{0,.39f,1}, Shader.TileMode.CLAMP));
        c.drawCircle(0,0,144,p);
        for(int i=1;i<=8;i++){
            line(i%3==0?0x997D84F7:0x4A7B68ED,.7f);
            c.drawOval(-48-i*12,-28-i*3,48+i*12,28+i*3,p);
        }
        color(Color.WHITE);
        p.setShader(new RadialGradient(0,0,46,new int[]{0xffFFFFFF,0xffD1E6FF,0xff4D78FF,0x004163F9},
                new float[]{0,.62f,.72f,1}, Shader.TileMode.CLAMP));
        c.drawCircle(0,0,46,p);
        gradient(0xff080726,0xff080A18,0,30);c.drawCircle(0,0,26,p);
        line(0xffBCBEFF,1.3f);c.drawArc(-78,-26,78,26,0,180,false,p);
        color(0xffFFF3FE);c.drawCircle(76,-6,3,p);
        c.restore();
        if(banner){gradient(0xff211A3B,0x00241C40,wide*.85f,0);c.drawRect(0,0,wide,120,p);}
    }
    private void aura(Canvas c,float wide){
        gradient(0xff352365,0xff301444,wide,120);c.drawRect(0,0,wide,120,p);
        stars(c,wide,18);
        for(int k=0;k<34;k++){
            float t=k/33f;
            Path path=new Path();
            path.moveTo(-2,77-22*t);
            path.cubicTo(wide*.27f,115-22*t,wide*.24f,6+42*t,wide*.48f,36+24*t);
            path.cubicTo(wide*.65f,48+34*t,wide*.72f,128-60*t,wide+2,29+20*t);
            line(Color.WHITE,1.15f);
            p.setShader(new LinearGradient(0,0,wide,12,new int[]{0xffEA5D86,0xffF8A8D9,0xffC6A0FF,0xff5FF7F2},null,Shader.TileMode.CLAMP));
            p.setAlpha(88+(int)(153*Math.pow(t,3)));c.drawPath(path,p);
        }
        line(0xeeFFFFFF,3);
        for(int i=-3;i<=3;i++){
            float a=new float[]{19,11,15,6}[Math.abs(i)];
            c.drawLine(wide/2+i*6,59-a,wide/2+i*6,59+a,p);
        }
    }
    private Path polygon(float... xy){
        Path path=new Path();path.moveTo(xy[0],xy[1]);
        for(int i=2;i<xy.length;i+=2)path.lineTo(xy[i],xy[i+1]);
        path.close();return path;
    }
    private void box(Canvas c,float x,float y,float s) {
        c.save();c.translate(x,y);c.scale(s,s);
        color(0xffFFE1A0);c.drawPath(polygon(0,-29,33,-12,0,5,-33,-12),p);
        color(0xffFFB04E);c.drawPath(polygon(-33,-12,0,5,0,42,-33,24),p);
        color(0xffE87937);c.drawPath(polygon(33,-12,0,5,0,42,33,24),p);
        color(0xffFFF8D6);c.drawPath(polygon(-20,-19,-12,-23,21,-6,13,-2),p);
        color(0xffFFDA8F);c.drawPath(polygon(13,-2,21,-6,21,5,13,9),p);
        color(0xffFFF5D6);c.drawPath(polygon(-26,5,-10,13,-10,24,-26,16),p);
        c.restore();
    }
    private void boxes(Canvas c,float wide){
        gradient(0xff6B331F,0xffC16A3B,wide,120);c.drawRect(0,0,wide,120,p);
        for(float x=-4;x<wide;x+=10)for(int y=0;y<125;y+=10){color(0x38FFDBA4);c.drawCircle(x,y,.7f,p);}
        box(c,wide/2-21,63,.74f);box(c,wide/2+21,63,.74f);box(c,wide/2,36,.75f);
    }
    private void sigil(Canvas c,float wide){
        gradient(0xff103A39,0xff227A67,wide,120);c.drawRect(0,0,wide,120,p);stars(c,wide,17);
        c.save();c.translate(wide/2,60);
        line(0x66DEFFF3,1);c.drawCircle(0,0,43,p);c.drawCircle(0,0,50,p);
        for(int i=0;i<8;i++){
            c.rotate(45);
            line(0xffAEF8CB,2);
            c.drawPath(polygon(0,-40,13,-19,0,-6,-13,-19),p);
            color(0xffDDF99F);c.drawCircle(0,-48,2,p);
        }
        c.restore();
    }
    private void potato(Canvas c,float wide){
        gradient(0xff34442D,0xff879649,wide,120);c.drawRect(0,0,wide,120,p);stars(c,wide,20);

    }
}
