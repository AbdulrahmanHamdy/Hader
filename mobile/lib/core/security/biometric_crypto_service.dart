import 'package:flutter/services.dart';

enum BiometricAvailability {
  available,
  noHardware,
  noneEnrolled,
  unavailable,
}

enum BiometricSignErrorCode {
  keyInvalidated,
  keyNotFound,
  cancelled,
  lockout,
  failed,
}

class BiometricCryptoException implements Exception {
  final BiometricSignErrorCode code;
  final String message;

  const BiometricCryptoException(this.code, this.message);

  @override
  String toString() => 'BiometricCryptoException($code): $message';
}

class BiometricCryptoService {
  static const MethodChannel _channel =
      MethodChannel('com.hader.app/biometric_crypto');

  static String keyAliasForEmail(String email) =>
      'hader_ec_p256_${email.trim().toLowerCase()}';

  Future<BiometricAvailability> checkAvailability() async {
    try {
      final status = await _channel.invokeMethod<String>('checkAvailability');
      return switch (status) {
        'AVAILABLE' => BiometricAvailability.available,
        'NO_HARDWARE' => BiometricAvailability.noHardware,
        'NONE_ENROLLED' => BiometricAvailability.noneEnrolled,
        _ => BiometricAvailability.unavailable,
      };
    } on PlatformException {
      return BiometricAvailability.unavailable;
    }
  }

  Future<bool> hasKey(String alias) async {
    try {
      return await _channel.invokeMethod<bool>('hasKey', {'alias': alias}) ??
          false;
    } on PlatformException {
      return false;
    }
  }

  Future<void> deleteKey(String alias) async {
    try {
      await _channel.invokeMethod<bool>('deleteKey', {'alias': alias});
    } on PlatformException {
      // Best-effort cleanup
    }
  }

  Future<String> generateKeyPair(String alias) async {
    try {
      final spki = await _channel.invokeMethod<String>(
        'generateKeyPair',
        {'alias': alias},
      );
      if (spki == null || spki.isEmpty) {
        throw const BiometricCryptoException(
          BiometricSignErrorCode.failed,
          'Empty public key returned.',
        );
      }
      return spki;
    } on PlatformException catch (e) {
      throw BiometricCryptoException(
        BiometricSignErrorCode.failed,
        e.message ?? 'Key generation failed.',
      );
    }
  }

  Future<String> signChallenge({
    required String alias,
    required String nonce,
    required String promptTitle,
    required String promptSubtitle,
    required String cancelLabel,
  }) async {
    try {
      final signature = await _channel.invokeMethod<String>('signChallenge', {
        'alias': alias,
        'nonce': nonce,
        'promptTitle': promptTitle,
        'promptSubtitle': promptSubtitle,
        'cancelLabel': cancelLabel,
      });
      if (signature == null || signature.isEmpty) {
        throw const BiometricCryptoException(
          BiometricSignErrorCode.failed,
          'Empty signature returned.',
        );
      }
      return signature;
    } on PlatformException catch (e) {
      final code = switch (e.code) {
        'BIOMETRIC_KEY_INVALIDATED' => BiometricSignErrorCode.keyInvalidated,
        'KEY_NOT_FOUND' => BiometricSignErrorCode.keyNotFound,
        'BIOMETRIC_CANCELLED' => BiometricSignErrorCode.cancelled,
        'BIOMETRIC_LOCKOUT' => BiometricSignErrorCode.lockout,
        _ => BiometricSignErrorCode.failed,
      };
      throw BiometricCryptoException(code, e.message ?? 'Biometric sign error.');
    }
  }
}
