// Build a looping GIF from the 25 fps in-game reel. Run from the repository root.
// clang -O2 -fobjc-arc -framework Foundation -framework CoreGraphics -framework ImageIO tools/mac/teaser.m -o .tools/teaser
#import <Foundation/Foundation.h>
#import <CoreGraphics/CoreGraphics.h>
#import <ImageIO/ImageIO.h>
#include <limits.h>
#include <math.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

enum { Cells=32768, MaxColors=128 };
typedef struct { uint64_t count, sum[3]; } Samples;
typedef struct { uint8_t rgb[3]; } Color;
static Samples histogram[Cells];
static Color mean[Cells], seeds[MaxColors];
static uint8_t indexFor[Cells];

static void check(BOOL good,NSString *message){
    if(!good){fprintf(stderr,"teaser: %s\n",message.UTF8String);exit(1);}
}
static int number(char *arg,int minimum,int maximum){
    char *end;
    long n=strtol(arg,&end,10);
    check(end!=arg&&!*end&&n>=minimum&&n<=maximum,[NSString stringWithFormat:@"Invalid argument %s",arg]);
    return (int)n;
}

// Downsample in sRGB, retaining one 15-bit histogram cell per output pixel.
static BOOL useRestReel,visits;
static NSData *frame(int id,int width,int *height){
    NSString *path=[NSString stringWithFormat:@".tools/%@/%04d.jpg",visits?@"visits-reel":useRestReel?@"rest-reel":@"reel",id];
    CGImageSourceRef src=CGImageSourceCreateWithURL((__bridge CFURLRef)[NSURL fileURLWithPath:path],NULL);
    CGImageRef image=src?CGImageSourceCreateImageAtIndex(src,0,NULL):NULL;
    if(src)CFRelease(src);
    check(image!=NULL,[@"Cannot read " stringByAppendingString:path]);
    long h=lround((double)width*CGImageGetHeight(image)/CGImageGetWidth(image));
    check(h>0&&h<=65535&&(!*height||*height==h),[@"Unexpected aspect ratio in " stringByAppendingString:path]);
    *height=(int)h;
    CGColorSpaceRef space=CGColorSpaceCreateWithName(kCGColorSpaceSRGB);
    CGContextRef ctx=CGBitmapContextCreate(NULL,width,h,8,4*width,space,kCGBitmapByteOrder32Big|kCGImageAlphaNoneSkipLast);
    CGColorSpaceRelease(space);
    check(ctx!=NULL,@"Cannot allocate the thumbnail");
    CGContextSetInterpolationQuality(ctx,kCGInterpolationHigh);
    CGContextDrawImage(ctx,CGRectMake(0,0,width,h),image);
    CGImageRelease(image);
    size_t pixels=width*h;
    NSMutableData *cells=[NSMutableData dataWithLength:pixels*sizeof(uint16_t)];
    uint16_t *out=cells.mutableBytes;
    const uint8_t *p=CGBitmapContextGetData(ctx);
    for(size_t i=0;i<pixels;i++,p+=4){
        int key=((p[0]>>3)<<10)|((p[1]>>3)<<5)|(p[2]>>3);
        out[i]=key;
        histogram[key].count++;
        for(int c=0;c<3;c++)histogram[key].sum[c]+=p[c];
    }
    CGContextRelease(ctx);
    return cells;
}

static Color average(Samples s){
    Color color;
    for(int c=0;c<3;c++)color.rgb[c]=(s.sum[c]+s.count/2)/s.count;
    return color;
}
static int errorSquared(Color a,Color b){
    int r=a.rgb[0]-b.rgb[0],g=a.rgb[1]-b.rgb[1],bDiff=a.rgb[2]-b.rgb[2];
    return 2*r*r+3*g*g+bDiff*bDiff;
}
// One palette for the whole clip avoids colour flicker and noisy dithering.
// Seed each successive colour from the cell with the largest remaining error.
static void prepare(){
    int best=0,dist[Cells];
    for(int i=0;i<Cells;i++){
        if(histogram[i].count>histogram[best].count)best=i;
        if(histogram[i].count)mean[i]=average(histogram[i]);
        dist[i]=INT_MAX;
    }
    for(int j=0;j<MaxColors;j++){
        seeds[j]=mean[best];
        uint64_t worst=0;
        for(int i=0;i<Cells;i++)if(histogram[i].count){
            int d=errorSquared(mean[i],seeds[j]);
            if(d<dist[i])dist[i]=d;
            uint64_t score=histogram[i].count*dist[i];
            if(score>worst){worst=score;best=i;}
        }
    }
}
static CGColorSpaceRef palette(int count){
    Color colors[MaxColors];
    memcpy(colors,seeds,sizeof(colors));
    for(int step=0;step<5;step++){
        Samples groups[MaxColors]={0};
        for(int i=0;i<Cells;i++)if(histogram[i].count){
            int best=0,dist=INT_MAX;
            for(int j=0;j<count;j++){
                int d=errorSquared(mean[i],colors[j]);
                if(d<dist){dist=d;best=j;}
            }
            indexFor[i]=best;
            groups[best].count+=histogram[i].count;
            for(int c=0;c<3;c++)groups[best].sum[c]+=histogram[i].sum[c];
        }
        for(int j=0;j<count;j++)if(groups[j].count)colors[j]=average(groups[j]);
    }
    CGColorSpaceRef base=CGColorSpaceCreateWithName(kCGColorSpaceSRGB);
    CGColorSpaceRef indexed=CGColorSpaceCreateIndexed(base,count-1,(const uint8_t *)colors);
    CGColorSpaceRelease(base);
    check(indexed!=NULL,@"Cannot create GIF palette");
    return indexed;
}

static NSData *encode(NSArray<NSData *> *frames,int width,int height,int stride,int colors){
    CGColorSpaceRef space=palette(colors);
    NSMutableData *data=[NSMutableData data];
    CGImageDestinationRef dest=CGImageDestinationCreateWithData((__bridge CFMutableDataRef)data,
        CFSTR("com.compuserve.gif"),frames.count,NULL);
    check(dest!=NULL,@"Cannot create GIF encoder");
    NSString *gif=(__bridge NSString *)kCGImagePropertyGIFDictionary;
    NSDictionary *properties=@{gif:@{(__bridge NSString *)kCGImagePropertyGIFLoopCount:@0}};
    CGImageDestinationSetProperties(dest,(__bridge CFDictionaryRef)properties);
    NSNumber *delay=@(stride/25.0);
    NSDictionary *timing=@{gif:@{(__bridge NSString *)kCGImagePropertyGIFDelayTime:delay,
                                 (__bridge NSString *)kCGImagePropertyGIFUnclampedDelayTime:delay}};
    size_t pixels=(size_t)width*height;
    for(NSData *cells in frames)@autoreleasepool{
        const uint16_t *src=cells.bytes;
        NSMutableData *bytes=[NSMutableData dataWithLength:pixels];
        uint8_t *out=bytes.mutableBytes;
        for(size_t i=0;i<pixels;i++)out[i]=indexFor[src[i]];
        CGDataProviderRef provider=CGDataProviderCreateWithCFData((__bridge CFDataRef)bytes);
        CGImageRef image=CGImageCreate(width,height,8,8,width,space,(CGBitmapInfo)kCGImageAlphaNone,
                                      provider,NULL,false,kCGRenderingIntentDefault);
        CGDataProviderRelease(provider);
        check(image!=NULL,@"Cannot create indexed frame");
        CGImageDestinationAddImage(dest,image,(__bridge CFDictionaryRef)timing);
        CGImageRelease(image);
    }
    check(CGImageDestinationFinalize(dest),@"GIF encoding failed");
    CFRelease(dest);
    CGColorSpaceRelease(space);
    return data;
}

int main(int argc,char **argv){@autoreleasepool{
    visits=argc==7&&strcmp(argv[6],"--visits")==0;
    useRestReel=visits||(argc==7&&strcmp(argv[6],"--rest")==0);
    check(argc==6||useRestReel,@"Usage: .tools/teaser <output.gif> <width> <stride> <startFrame> <count> [--rest|--visits]");
    int width=number(argv[2],1,65535),stride=number(argv[3],1,16383);
    int start=number(argv[4],0,INT_MAX),count=number(argv[5],1,INT_MAX);
    check(count-1<=(INT_MAX-start)/stride,@"Frame range too large");
    NSMutableArray<NSData *> *frames=[NSMutableArray array];
    int height=0;
    for(int i=0;i<count;i++)@autoreleasepool{
        [frames addObject:frame(start+i*stride,width,&height)];
    }
    prepare();
    // Keep the richest palette that fits the teaser budget at the chosen dimensions.
    size_t target=MAX(useRestReel?765000:638000,(size_t)width*height*count*28/100);
    NSData *gif=nil;
    int used=0;
    for(int n=MaxColors;n>=16;n/=2)@autoreleasepool{
        NSData *candidate=encode(frames,width,height,stride,n);
        if(!gif||candidate.length<gif.length){gif=candidate;used=n;}
        if(gif.length<=target)break;
    }
    NSError *err=nil;
    if(![gif writeToFile:@(argv[1]) options:NSDataWritingAtomic error:&err]){
        fprintf(stderr,"%s\n",err.localizedDescription.UTF8String);return 1;
    }
    printf("%s  %d x %d  %d frames  %.2f s  %d colours  %zu bytes\n",
           argv[1],width,height,count,count*(stride/25.),used,(size_t)gif.length);
    return 0;
}}
