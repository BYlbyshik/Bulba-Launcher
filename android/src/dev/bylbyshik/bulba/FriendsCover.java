package dev.bylbyshik.bulba;

import android.animation.ValueAnimator;
import android.content.Context;
import android.graphics.*;
import android.view.View;
import android.view.animation.LinearInterpolator;

/** The shared illustration is decoded once per activity, with no background timer. */
final class FriendsCover extends View {
    private final Paint brush=new Paint(Paint.ANTI_ALIAS_FLAG | Paint.FILTER_BITMAP_FLAG);
    private final Bitmap illustration;
    private final RectF destination=new RectF();
    private final Path heart=new Path();
    private final ValueAnimator wave=ValueAnimator.ofFloat(0f,1f);
    private float progress=1f;

    FriendsCover(Context context,Bitmap illustration,boolean interactive) {
        super(context);
        this.illustration=illustration;
        heart.moveTo(0,12);
        heart.cubicTo(-24,-3,-9,-18,0,-8);
        heart.cubicTo(9,-18,24,-3,0,12);
        heart.close();
        if(interactive){
            setContentDescription("Бульба и котёнок. Подарить сердечко");
            wave.setDuration(960);
            wave.setInterpolator(new LinearInterpolator());
            wave.addUpdateListener(a->{progress=(Float)a.getAnimatedValue();invalidate();});
            setOnClickListener(v->{
                removeCallbacks(clear);
                wave.cancel();
                if(ValueAnimator.areAnimatorsEnabled())wave.start();
                else {progress=.4f;invalidate();postDelayed(clear,720);}
            });
        }else setImportantForAccessibility(IMPORTANT_FOR_ACCESSIBILITY_NO);
    }
    private final Runnable clear=()->{progress=1f;invalidate();};
    @Override protected void onDetachedFromWindow(){
        removeCallbacks(clear);wave.cancel();super.onDetachedFromWindow();
    }
    @Override protected void onSizeChanged(int w,int h,int oldW,int oldH){
        float s=Math.min(.98f*w/illustration.getWidth(),.92f*h/illustration.getHeight());
        float halfW=illustration.getWidth()*s/2,halfH=illustration.getHeight()*s/2;
        destination.set(w*.5f-halfW,h*.505f-halfH,w*.5f+halfW,h*.505f+halfH);
    }
    private void drawHeart(Canvas c,float x,float y,float zoom,float angle,int alpha){
        c.save();c.translate(x,y);c.rotate(angle);c.scale(zoom,zoom);
        brush.setColor(0xFFFF7B88);brush.setAlpha(alpha);c.drawPath(heart,brush);
        brush.setColor(0xFFFFD1BF);brush.setAlpha(alpha);c.drawCircle(-7,-6,2.4f,brush);
        c.restore();
    }
    @Override protected void onDraw(Canvas c) {
        float w=getWidth(),h=getHeight(),unit=Math.min(w/320f,h/198f);
        brush.setColor(Color.WHITE);
        c.drawBitmap(illustration,null,destination,brush);
        drawHeart(c,destination.left+destination.width()*.165f,h*.23f,unit*.68f,-13,255);
        drawHeart(c,destination.left+destination.width()*.09f,h*.31f,unit*.4f,15,230);
        if(progress>=1)return;
        float rise=1-(1-progress)*(1-progress);
        float pop=.6f+Math.min(1,progress*4)+.3f*(float)Math.sin(progress*Math.PI);
        float x=destination.left+destination.width()*.31f,y=h*(.41f-.29f*rise);
        int alpha=(int)(255*Math.min(1,(1-progress)*3f));
        drawHeart(c,x,y,pop*unit,15-27*progress,alpha);
        drawHeart(c,x+29*unit,y+14*unit,unit*.54f*pop,18,alpha);
    }
}
