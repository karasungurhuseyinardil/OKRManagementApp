/**
 * How a role's name reads on screen.
 *
 * The three roles the seeder creates are part of the application, not data
 * somebody typed: their names double as the words the permission matrix and the
 * API use. Left raw they would read as English in a Turkish interface, so the
 * screen says them in the chosen language while the stored name - the one sent
 * to the API and shown in the rename field - stays exactly as it is.
 *
 * A role someone created themselves is their words; it is shown as written.
 */

const SYSTEM_ROLES = ['Admin', 'Manager', 'User'];

export const roleName = (t, name) => {
    if (!name) {
        return '';
    }

    const match = SYSTEM_ROLES.find((role) => role.toLowerCase() === name.trim().toLowerCase());

    return match ? t(`roleNames.${match}`) : name;
};
