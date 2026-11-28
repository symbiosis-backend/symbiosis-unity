#import <Foundation/Foundation.h>
#import <Security/Security.h>
#include <stdlib.h>
#include <string.h>

namespace {
NSString *const kSymbiosisKeychainService = @"com.ozkullar.dlsymbiosis.session";

NSString *StringFromUtf8(const char *value) {
    return value == NULL ? nil : [NSString stringWithUTF8String:value];
}

NSMutableDictionary *BaseQuery(const char *account) {
    NSString *key = StringFromUtf8(account);
    if (key.length == 0) return nil;
    return [@{
        (__bridge id)kSecClass: (__bridge id)kSecClassGenericPassword,
        (__bridge id)kSecAttrService: kSymbiosisKeychainService,
        (__bridge id)kSecAttrAccount: key
    } mutableCopy];
}
}

extern "C" int SymbiosisKeychainLoad(const char *account, char **token) {
    if (token != NULL) *token = NULL;
    NSMutableDictionary *query = BaseQuery(account);
    if (query == nil || token == NULL) return errSecParam;
    query[(__bridge id)kSecReturnData] = @YES;
    query[(__bridge id)kSecMatchLimit] = (__bridge id)kSecMatchLimitOne;

    CFTypeRef result = NULL;
    OSStatus status = SecItemCopyMatching((__bridge CFDictionaryRef)query, &result);
    if (status != errSecSuccess) return status;
    NSData *data = CFBridgingRelease(result);
    if (data.length == 0) return errSecDecode;

    char *copy = static_cast<char *>(malloc(data.length + 1));
    if (copy == NULL) return errSecAllocate;
    memcpy(copy, data.bytes, data.length);
    copy[data.length] = '\0';
    *token = copy;
    return errSecSuccess;
}

extern "C" bool SymbiosisKeychainSave(const char *account, const char *token) {
    NSMutableDictionary *query = BaseQuery(account);
    NSString *value = StringFromUtf8(token);
    if (query == nil || value.length == 0) return false;

    SecItemDelete((__bridge CFDictionaryRef)query);
    NSData *data = [value dataUsingEncoding:NSUTF8StringEncoding];
    query[(__bridge id)kSecValueData] = data;
    query[(__bridge id)kSecAttrAccessible] = (__bridge id)kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly;
    return SecItemAdd((__bridge CFDictionaryRef)query, NULL) == errSecSuccess;
}

extern "C" bool SymbiosisKeychainClear(const char *account) {
    NSMutableDictionary *query = BaseQuery(account);
    if (query == nil) return false;
    OSStatus status = SecItemDelete((__bridge CFDictionaryRef)query);
    return status == errSecSuccess || status == errSecItemNotFound;
}

extern "C" void SymbiosisKeychainFree(void *value) {
    free(value);
}
