/// Every page's path. The extra pages hang under [more], the fifth tab.
abstract final class Routes {
  static const splash = '/splash';
  static const login = '/login';
  static const forgotPassword = '/forgot-password';
  static const changePassword = '/change-password';
  static const dashboard = '/';
  static const okrs = '/okrs';
  static const suggestions = '/suggestions';
  static const notifications = '/notifications';
  static const more = '/more';
  static const team = '/more/team';
  static const companyOkrs = '/more/company';
  static const reports = '/more/reports';
  static const orgTree = '/more/org';
  static const admin = '/more/admin';

  static String teamMember(int id, String name) => '$team/$id?name=${Uri.encodeQueryComponent(name)}';

  static String companyObjective(int id) => '$companyOkrs/$id';
}
