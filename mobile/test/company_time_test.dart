import 'package:flutter_test/flutter_test.dart';
import 'package:hader_mobile/core/time/company_time.dart';

void main() {
  group('CompanyTime Africa/Cairo conversions & DST', () {
    test('parseUtc treats timestamps with or without Z strictly as UTC', () {
      final withZ = CompanyTime.parseUtc('2027-01-01T12:35:00Z');
      final withoutZ = CompanyTime.parseUtc('2027-01-01T12:35:00');

      expect(withZ.isUtc, isTrue);
      expect(withoutZ.isUtc, isTrue);
      expect(withZ, equals(DateTime.utc(2027, 1, 1, 12, 35)));
      expect(withoutZ, equals(DateTime.utc(2027, 1, 1, 12, 35)));

      // Reported issue: 12:35 UTC in Egypt winter (UTC+2) must format as 14:35
      expect(CompanyTime.formatTime(withZ), equals('14:35'));
      expect(CompanyTime.formatTime(withoutZ), equals('14:35'));
    });

    test('handles Egypt summer DST (UTC+3) without hardcoded +2 offset', () {
      final summerUtc = CompanyTime.parseUtc('2026-07-15T11:35:00Z');
      expect(CompanyTime.formatTime(summerUtc), equals('14:35'));

      final winterUtc = CompanyTime.parseUtc('2027-01-15T11:35:00Z');
      expect(CompanyTime.formatTime(winterUtc), equals('13:35'));
    });

    test('handles Egypt DST spring-forward and fall-back transitions', () {
      // 2026-04-24 spring-forward at 00:00 -> 01:00 (UTC+2 -> UTC+3)
      final beforeSpring = DateTime.utc(2026, 4, 23, 21, 59);
      final afterSpring = DateTime.utc(2026, 4, 23, 22, 0);
      expect(CompanyTime.formatDate(beforeSpring), equals('2026-04-23'));
      expect(CompanyTime.formatTime(beforeSpring), equals('23:59'));
      expect(CompanyTime.formatDate(afterSpring), equals('2026-04-24'));
      expect(CompanyTime.formatTime(afterSpring), equals('01:00'));

      // 2026-10-29 fall-back (UTC+3 -> UTC+2)
      final summerEvening = DateTime.utc(2026, 10, 29, 20, 30); // 23:30 +03
      final winterEvening = DateTime.utc(2026, 10, 29, 21, 30); // 23:30 +02
      expect(CompanyTime.formatTime(summerEvening), equals('23:30'));
      expect(CompanyTime.formatTime(winterEvening), equals('23:30'));
    });

    test('wallClockToUtc converts Cairo picked times back to exact UTC instants', () {
      final winterUtc = CompanyTime.wallClockToUtc(
        year: 2027,
        month: 1,
        day: 1,
        hour: 14,
        minute: 35,
      );
      expect(winterUtc, equals(DateTime.utc(2027, 1, 1, 12, 35)));

      final summerUtc = CompanyTime.wallClockToUtc(
        year: 2026,
        month: 7,
        day: 15,
        hour: 14,
        minute: 35,
      );
      expect(summerUtc, equals(DateTime.utc(2026, 7, 15, 11, 35)));
    });
  });
}
