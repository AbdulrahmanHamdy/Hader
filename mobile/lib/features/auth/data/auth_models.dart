import 'package:hader_mobile/core/time/company_time.dart';

enum UserRole {
  employee,
  admin;

  static UserRole fromApi(String value) {
    return value.toLowerCase() == 'admin' ? UserRole.admin : UserRole.employee;
  }
}

class UserProfile {
  final String id;
  final String fullName;
  final String email;
  final String? phone;
  final UserRole role;
  final String? jobTitle;
  final String deviceId;
  final String? companyId;
  final String? companyName;
  final String? adminTier;

  const UserProfile({
    required this.id,
    required this.fullName,
    required this.email,
    required this.phone,
    required this.role,
    required this.jobTitle,
    required this.deviceId,
    this.companyId,
    this.companyName,
    this.adminTier,
  });

  factory UserProfile.fromJson(Map<String, dynamic> json) {
    return UserProfile(
      id: json['id'] as String,
      fullName: json['fullName'] as String,
      email: json['email'] as String,
      phone: json['phone'] as String?,
      role: UserRole.fromApi((json['role'] as String?) ?? 'Employee'),
      jobTitle: json['jobTitle'] as String?,
      deviceId: (json['deviceId'] as String?) ?? '',
      companyId: json['companyId'] as String?,
      companyName: json['companyName'] as String?,
      adminTier: json['adminTier'] as String?,
    );
  }

  Map<String, dynamic> toJson() => {
        'id': id,
        'fullName': fullName,
        'email': email,
        'phone': phone,
        'role': role == UserRole.admin ? 'Admin' : 'Employee',
        'jobTitle': jobTitle,
        'deviceId': deviceId,
        if (companyId != null) 'companyId': companyId,
        if (companyName != null) 'companyName': companyName,
        if (adminTier != null) 'adminTier': adminTier,
      };
}

class LoginResult {
  final String nextStep;
  final String? onboardingToken;
  final String? challengeId;
  final String? nonce;

  const LoginResult({
    required this.nextStep,
    this.onboardingToken,
    this.challengeId,
    this.nonce,
  });

  factory LoginResult.fromJson(Map<String, dynamic> json) {
    return LoginResult(
      nextStep: json['nextStep'] as String,
      onboardingToken: json['onboardingToken'] as String?,
      challengeId: json['challengeId'] as String?,
      nonce: json['nonce'] as String?,
    );
  }
}

class ChallengeResult {
  final String challengeId;
  final String nonce;
  final DateTime expiresAtUtc;

  const ChallengeResult({
    required this.challengeId,
    required this.nonce,
    required this.expiresAtUtc,
  });

  factory ChallengeResult.fromJson(Map<String, dynamic> json) {
    return ChallengeResult(
      challengeId: json['challengeId'] as String,
      nonce: json['nonce'] as String,
      expiresAtUtc: CompanyTime.parseUtc(json['expiresAtUtc'] as String),
    );
  }
}

class RegisterDeviceResult {
  final String deviceId;
  final String challengeId;
  final String nonce;

  const RegisterDeviceResult({
    required this.deviceId,
    required this.challengeId,
    required this.nonce,
  });

  factory RegisterDeviceResult.fromJson(Map<String, dynamic> json) {
    return RegisterDeviceResult(
      deviceId: json['deviceId'] as String,
      challengeId: json['challengeId'] as String,
      nonce: json['nonce'] as String,
    );
  }
}

class AuthTokensResult {
  final String accessToken;
  final String refreshToken;
  final UserProfile user;
  final Map<String, dynamic> rawUserJson;

  const AuthTokensResult({
    required this.accessToken,
    required this.refreshToken,
    required this.user,
    required this.rawUserJson,
  });

  factory AuthTokensResult.fromJson(Map<String, dynamic> json) {
    final userMap = json['user'] as Map<String, dynamic>;
    return AuthTokensResult(
      accessToken: json['accessToken'] as String,
      refreshToken: json['refreshToken'] as String,
      user: UserProfile.fromJson(userMap),
      rawUserJson: userMap,
    );
  }
}
