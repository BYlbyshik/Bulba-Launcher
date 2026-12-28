package dev.bylbyshik.bulba;

import android.animation.ValueAnimator;
import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.drawable.Drawable;
import android.view.View;
import android.view.animation.LinearInterpolator;

/** Compact illustration for the empty downloads and update pages.
 * The kitten blinks once when the page opens. No ambient animation loop. */
final class KittenScene extends View {
    private final Drawable kitten, paws, friend;
    private final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path heart=new Path();
    private final ValueAnimator greeting;
    private float t=1;

    KittenScene(Context context,boolean greet){
        super(context);
        kitten=vector("kitten");
        paws=vector("kitten_paws");
        friend=vector("kitten_yarn");
        heart.moveTo(0,12);
        heart.cubicTo(-24,-3,-9,-18,0,-8);
        heart.cubicTo(9,-18,24,-3,0,12);
        heart.close();
        setImportantForAccessibility(IMPORTANT_FOR_ACCESSIBILITY_NO);
        if(greet && ValueAnimator.areAnimatorsEnabled()){
            t=0;
            greeting=ValueAnimator.ofFloat(0,1);
            greeting.setInterpolator(new LinearInterpolator());
            greeting.setDuration(820);
            greeting.addUpdateListener(a->{t=(Float)a.getAnimatedValue();invalidate();});
        }else greeting=null;
    }
    private Drawable vector(String name) {
        return getResources().getDrawable(getResources().getIdentifier(name,"drawable",getContext().getPackageName()),null);
    }
    @Override protected void onAttachedToWindow(){
        super.onAttachedToWindow();
        if(greeting!=null && t==0)greeting.start();
    }
    @Override protected void onDetachedFromWindow(){
        if(greeting!=null)greeting.cancel();
        super.onDetachedFromWindow();
    }
    private void eye(Canvas c,int x,int y,float scale){
        c.save();c.translate(x,y);
        if(scale<.2f){
            p.setColor(0xFF472317);p.setStyle(Paint.Style.STROKE);p.setStrokeCap(Paint.Cap.ROUND);p.setStrokeWidth(4);
            c.drawArc(-9,-2,9,10,199,142,false,p);
            p.setStyle(Paint.Style.FILL);
        }else{
            c.scale(1,scale);
            p.setColor(0xFF472317);c.drawOval(-9,-12,9,12,p);
            p.setColor(0xFF95492C);c.drawOval(-4,6,4,10,p);
            p.setColor(0xFFFFF8D8);c.drawCircle(-2.7f,-4.5f,3.8f,p);c.drawCircle(3.2f,3.2f,1.8f,p);
        }
        c.restore();
    }
    private void spark(Canvas c,float x,float y,float zoom,float angle){
        c.save();c.translate(x,y);c.rotate(angle);c.scale(zoom,zoom);
        p.setColor(0xFFFF8293);c.drawPath(heart,p);
        p.setColor(0xFFFFD1BF);c.drawCircle(-7,-6,2.4f,p);
        c.restore();
    }
    @Override protected void onDraw(Canvas c) {
        float s=Math.min(getWidth()/320f,getHeight()/218f)*.96f;
        c.save();c.translate((getWidth()-320*s)/2,(getHeight()-218*s)/2);c.scale(s,s);
        c.translate(-10,0);
        p.setColor(0x390B0D06);c.drawOval(32,186,278,216,p);
        float enter=1-Math.min(1,t/.42f);
        c.save();c.translate(-22*enter*enter,14*enter*enter);
        kitten.setBounds(0,0,320,218);kitten.draw(c);
        float blink=Math.min(1,Math.abs(t-.60f)/.095f);
        c.save();c.rotate(-8,216,80);eye(c,191,75,blink);eye(c,239,75,blink);c.restore();
        c.restore();
        friend.setBounds(0,0,320,218);friend.draw(c);
        paws.setBounds(0,0,320,218);paws.draw(c);
        float pop=1+(float)Math.sin(t*Math.PI)*.17f;
        spark(c,105,42,pop,-16);spark(c,73,64,.55f*pop,12);
        spark(c,301,117,.53f*pop,16);
        c.restore();
    }
}
