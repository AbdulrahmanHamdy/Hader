import Flutter
import LocalAuthentication
import Security
import UIKit

@main
@objc class AppDelegate: FlutterAppDelegate, FlutterImplicitEngineDelegate {
  private static let channelName = "com.hader.app/biometric_crypto"

  override func application(
    _ application: UIApplication,
    didFinishLaunchingWithOptions launchOptions: [UIApplication.LaunchOptionsKey: Any]?
  ) -> Bool {
    return super.application(application, didFinishLaunchingWithOptions: launchOptions)
  }

  func didInitializeImplicitFlutterEngine(_ engineBridge: FlutterImplicitEngineBridge) {
    GeneratedPluginRegistrant.register(with: engineBridge.pluginRegistry)

    if let registrar = engineBridge.pluginRegistry.registrar(forPlugin: "BiometricCryptoChannel") {
      let channel = FlutterMethodChannel(name: Self.channelName, binaryMessenger: registrar.messenger())
      channel.setMethodCallHandler(handleMethodCall)
    }
  }

  private func handleMethodCall(_ call: FlutterMethodCall, result: @escaping FlutterResult) {
    let args = call.arguments as? [String: Any]

    switch call.method {
    case "checkAvailability":
      checkAvailability(result: result)
    case "hasKey":
      guard let alias = args?["alias"] as? String, !alias.isEmpty else {
        result(FlutterError(code: "INVALID_ARGS", message: "Key alias is required.", details: nil))
        return
      }
      result(loadPrivateKey(alias: alias, context: nil) != nil)
    case "deleteKey":
      guard let alias = args?["alias"] as? String, !alias.isEmpty else {
        result(FlutterError(code: "INVALID_ARGS", message: "Key alias is required.", details: nil))
        return
      }
      deleteKey(alias: alias)
      result(true)
    case "generateKeyPair":
      guard let alias = args?["alias"] as? String, !alias.isEmpty else {
        result(FlutterError(code: "INVALID_ARGS", message: "Key alias is required.", details: nil))
        return
      }
      generateKeyPair(alias: alias, result: result)
    case "signChallenge":
      guard let alias = args?["alias"] as? String,
            let nonce = args?["nonce"] as? String,
            !alias.isEmpty, !nonce.isEmpty else {
        result(FlutterError(code: "INVALID_ARGS", message: "Alias and nonce are required.", details: nil))
        return
      }
      let subtitle = (args?["promptSubtitle"] as? String) ?? "Confirm your identity"
      signChallenge(alias: alias, nonce: nonce, promptSubtitle: subtitle, result: result)
    default:
      result(FlutterMethodNotImplemented)
    }
  }

  private func checkAvailability(result: @escaping FlutterResult) {
    let context = LAContext()
    var error: NSError?
    if context.canEvaluatePolicy(.deviceOwnerAuthenticationWithBiometrics, error: &error) {
      result("AVAILABLE")
      return
    }

    if let laError = error as? LAError {
      switch laError.code {
      case .biometryNotAvailable:
        result("NO_HARDWARE")
      case .biometryNotEnrolled:
        result("NONE_ENROLLED")
      default:
        result("UNAVAILABLE")
      }
    } else {
      result("UNAVAILABLE")
    }
  }

  private func generateKeyPair(alias: String, result: @escaping FlutterResult) {
    deleteKey(alias: alias)

    var accessError: Unmanaged<CFError>?
    guard let access = SecAccessControlCreateWithFlags(
      kCFAllocatorDefault,
      kSecAttrAccessibleWhenUnlockedThisDeviceOnly,
      [.privateKeyUsage, .biometryCurrentSet],
      &accessError
    ) else {
      result(FlutterError(code: "KEY_GENERATION_FAILED", message: "Failed to create Secure Enclave access control.", details: nil))
      return
    }

    let tag = Data(alias.utf8)
    let attributes: [String: Any] = [
      kSecAttrKeyType as String: kSecAttrKeyTypeECSECPrimeRandom,
      kSecAttrKeySizeInBits as String: 256,
      kSecAttrTokenID as String: kSecAttrTokenIDSecureEnclave,
      kSecPrivateKeyAttrs as String: [
        kSecAttrIsPermanent as String: true,
        kSecAttrApplicationTag as String: tag,
        kSecAttrAccessControl as String: access
      ]
    ]

    var keyError: Unmanaged<CFError>?
    guard let privateKey = SecKeyCreateRandomKey(attributes as CFDictionary, &keyError) else {
      let msg = keyError?.takeRetainedValue().localizedDescription ?? "Secure Enclave key generation failed."
      result(FlutterError(code: "KEY_GENERATION_FAILED", message: msg, details: nil))
      return
    }

    guard let publicKey = SecKeyCopyPublicKey(privateKey) else {
      result(FlutterError(code: "KEY_GENERATION_FAILED", message: "Failed to extract public key.", details: nil))
      return
    }

    var exportError: Unmanaged<CFError>?
    guard let rawX963 = SecKeyCopyExternalRepresentation(publicKey, &exportError) as Data? else {
      result(FlutterError(code: "KEY_GENERATION_FAILED", message: "Failed to export public key.", details: nil))
      return
    }

    // Wrap 65-byte ANSI X9.63 uncompressed P-256 point in RFC 5480 X.509 SPKI DER header (26 bytes)
    let spkiHeader = Data([
      0x30, 0x59, 0x30, 0x13, 0x06, 0x07, 0x2A, 0x86, 0x48, 0xCE, 0x3D, 0x02, 0x01,
      0x06, 0x08, 0x2A, 0x86, 0x48, 0xCE, 0x3D, 0x03, 0x01, 0x07, 0x03, 0x42, 0x00
    ])
    let spkiData = spkiHeader + rawX963
    result(spkiData.base64EncodedString())
  }

  private func signChallenge(alias: String, nonce: String, promptSubtitle: String, result: @escaping FlutterResult) {
    let context = LAContext()
    context.localizedReason = promptSubtitle
    context.localizedFallbackTitle = ""

    guard let privateKey = loadPrivateKey(alias: alias, context: context) else {
      result(FlutterError(code: "BIOMETRIC_KEY_INVALIDATED", message: "Signing key missing or invalidated by biometric change.", details: nil))
      return
    }

    let nonceData = Data(nonce.utf8)
    DispatchQueue.global(qos: .userInitiated).async {
      var signError: Unmanaged<CFError>?
      let signature = SecKeyCreateSignature(
        privateKey,
        .ecdsaSignatureMessageX962SHA256,
        nonceData as CFData,
        &signError
      ) as Data?

      DispatchQueue.main.async {
        if let sig = signature {
          result(sig.base64EncodedString())
          return
        }

        let cfErr = signError?.takeRetainedValue()
        let nsErr = cfErr as Error? as NSError?
        let code: String
        if let nsErr = nsErr, nsErr.domain == LAError.errorDomain {
          switch LAError.Code(rawValue: nsErr.code) {
          case .userCancel, .systemCancel, .appCancel:
            code = "BIOMETRIC_CANCELLED"
          case .biometryLockout:
            code = "BIOMETRIC_LOCKOUT"
          default:
            code = "BIOMETRIC_FAILED"
          }
        } else if let nsErr = nsErr, nsErr.code == Int(errSecUserCanceled) {
          code = "BIOMETRIC_CANCELLED"
        } else {
          code = "BIOMETRIC_FAILED"
        }
        result(FlutterError(code: code, message: cfErr?.localizedDescription ?? "Biometric signing failed.", details: nil))
      }
    }
  }

  private func loadPrivateKey(alias: String, context: LAContext?) -> SecKey? {
    var query: [String: Any] = [
      kSecClass as String: kSecClassKey,
      kSecAttrApplicationTag as String: Data(alias.utf8),
      kSecAttrKeyType as String: kSecAttrKeyTypeECSECPrimeRandom,
      kSecReturnRef as String: true
    ]
    if let ctx = context {
      query[kSecUseAuthenticationContext as String] = ctx
    }

    var item: CFTypeRef?
    let status = SecItemCopyMatching(query as CFDictionary, &item)
    guard status == errSecSuccess else {
      return nil
    }
    return (item as! SecKey)
  }

  private func deleteKey(alias: String) {
    let query: [String: Any] = [
      kSecClass as String: kSecClassKey,
      kSecAttrApplicationTag as String: Data(alias.utf8),
      kSecAttrKeyType as String: kSecAttrKeyTypeECSECPrimeRandom
    ]
    SecItemDelete(query as CFDictionary)
  }
}
