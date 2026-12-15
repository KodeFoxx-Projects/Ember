#import <AppKit/AppKit.h>
static void fill(unsigned color){
    [[NSColor colorWithSRGBRed:(color>>16)/255. green:((color>>8)&255)/255. blue:(color&255)/255. alpha:1] setFill];
}
static void poly(unsigned color, int count, double a[]){
    NSBezierPath *path=[NSBezierPath bezierPath];
    [path moveToPoint:NSMakePoint(a[0],a[1])];
    for(int i=1;i<count;i++)[path lineToPoint:NSMakePoint(a[2*i],a[2*i+1])];
    [path closePath];fill(color);[path fill];
}
int main(void){
    @autoreleasepool {
        for(int s=16;s<=512;s*=2){
            for(int d=1;d<=2;d++){
                int n=s*d;
                NSBitmapImageRep *im=[[NSBitmapImageRep alloc] initWithBitmapDataPlanes:NULL pixelsWide:n pixelsHigh:n bitsPerSample:8 samplesPerPixel:4 hasAlpha:YES isPlanar:NO colorSpaceName:NSDeviceRGBColorSpace bytesPerRow:0 bitsPerPixel:0];
                NSGraphicsContext *ctx=[NSGraphicsContext graphicsContextWithBitmapImageRep:im];
                [NSGraphicsContext setCurrentContext:ctx];
                CGContextScaleCTM(ctx.CGContext,n/100.,n/100.);
                fill(0x102e32);
                [[NSBezierPath bezierPathWithRoundedRect:NSMakeRect(5,5,90,90) xRadius:21 yRadius:21] fill];
                fill(0xffcf73);
                [[NSBezierPath bezierPathWithOvalInRect:NSMakeRect(22,25,56,56)]fill];
                for(int j=0;j<2;j++){
                    [NSGraphicsContext saveGraphicsState];
                    if(j){CGContextTranslateCTM(ctx.CGContext,100,0);CGContextScaleCTM(ctx.CGContext,-1,1);}
                    poly(0xde4a16,5,(double[]){50,69,39,66,17,82,24,52,50,21});
                    poly(0x4c2630,3,(double[]){23,74,34,64,27,56});
                    poly(j?0xf46d20:0xff9b32,5,(double[]){50,69,39,66,24,51,50,22,50,69});
                    poly(0xfff0cc,5,(double[]){26,54,18,40,44,23,50,21,50,32});
                    poly(0x1b2533,3,(double[]){32,51,41,46,40,43});
                    [NSGraphicsContext restoreGraphicsState];
                }
                poly(0x16252b,3,(double[]){45,30,55,30,50,23});
                NSString *name=[NSString stringWithFormat:@"build/Ember.iconset/icon_%dx%d%@.png",s,s,d==1?@"":@"@2x"];
                [[im representationUsingType:NSBitmapImageFileTypePNG properties:@{}]writeToFile:name atomically:YES];
            }
        }
    }
    return 0;
}
