#import <Foundation/Foundation.h>

extern "C" bool SymbiosisContentStorageExcludeFromBackup(const char *path) {
    @autoreleasepool {
        if (path == NULL) return false;
        NSString *value = [NSString stringWithUTF8String:path];
        if (value.length == 0) return false;

        NSURL *url = [NSURL fileURLWithPath:value isDirectory:YES];
        NSError *error = nil;
        if (![url setResourceValue:@YES forKey:NSURLIsExcludedFromBackupKey error:&error])
            return false;

        NSNumber *excluded = nil;
        if (![url getResourceValue:&excluded forKey:NSURLIsExcludedFromBackupKey error:&error])
            return false;
        return excluded.boolValue;
    }
}
