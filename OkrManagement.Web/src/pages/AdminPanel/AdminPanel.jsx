/**
 * User, Role & Department Management Page (Admin Panel)
 * 
 * Admin-only page for managing users, roles and departments
 */

import { useState, useEffect, useRef, useCallback } from 'react';
import { useAuth } from '../../context/useAuth';
import { useFeedback } from '../../context/useFeedback';
import { useFormGuard } from '../../context/useFormGuard';
import { useI18n } from '../../context/useI18n';
import { roleName } from '../../i18n/roleName';
import {
    userService,
    roleService,
    departmentService,
    periodService,
    auditLogService
} from '../../services';
import { usePeriod } from '../../context/usePeriod';
import { MOCK_MODE, DEMO_USERS } from '../../config/api';
import { canOpenAdminPanel } from '../../config/permissions';
import {
    Users,
    Plus,
    RefreshCw,
    AlertCircle,
    Shield,
    Edit2,
    Trash2,
    X,
    Check,
    UserPlus,
    Save,
    Power,
    ToggleLeft,
    ToggleRight,
    Building2,
    Eye,
    PlusCircle,
    Pencil,
    CalendarRange,
    CalendarCheck,
    Lock,
    LockOpen,
    Search,
    ChevronLeft,
    ChevronRight,
    ScrollText,
    KeyRound,
    Mail,
    Copy,
    Building,
    FileSpreadsheet
} from 'lucide-react';
import CompaniesTab from './CompaniesTab';
import UserImportModal from './UserImportModal';
import DepartmentManagerPicker from './DepartmentManagerPicker';
import './AdminPanel.css';

// Mirrors AuditAction in OkrManagement.Common; the API filters by name.
const AUDIT_ACTIONS = [
    'UserCreated',
    'UserUpdated',
    'UserDeactivated',
    'UserReactivated',
    'UserDeleted',
    'RoleAssigned',
    'RoleRemoved',
    'RoleCreated',
    'RoleUpdated',
    'RoleDeleted',
    'ObjectiveDeleted',
    'CompanyObjectiveDeleted',
    'KeyResultDeleted',
    'PeriodCurrentChanged',
    'PeriodDeleted',
    'ObjectivesCarriedOver',
    'PeriodClosed',
    'PeriodReopened',
    'PasswordChanged',
    'PasswordReset',
    'PasswordResetByEmail'
];

// Mock role data
const MOCK_ROLES = [
    { id: 1, name: 'Admin' },
    { id: 2, name: 'Manager' },
    { id: 3, name: 'User' }
];

// Permission modules and actions - granular permission system
const PERMISSION_MODULES = [
    { id: 'Users', actions: ['View', 'Add', 'Edit', 'Delete'] },
    { id: 'Roles', actions: ['View', 'Add', 'Edit', 'Delete'] },
    { id: 'Departments', actions: ['View', 'Add', 'Edit', 'Delete'] },
    { id: 'CompanyOKRs', actions: ['View', 'Add', 'Edit', 'Delete'] },
    { id: 'TeamOKRs', actions: ['View', 'Add', 'Edit', 'Delete'] },
    { id: 'Periods', actions: ['View', 'Add', 'Edit', 'Delete'] },
    { id: 'AuditLogs', actions: ['View'] },
    { id: 'OrganizationTree', actions: ['View'] },
    { id: 'Reports', actions: ['View'] }
];

const ACTION_ICONS = {
    'View': Eye,
    'Add': PlusCircle,
    'Edit': Pencil,
    'Delete': Trash2
};

const AdminPanel = () => {
    const { hasRole, hasPermission, getUserId } = useAuth();
    // The header picker reads the same list, so it has to be told to reload.
    const { refreshPeriods } = usePeriod();

    // Check permissions (support both old and new granular permissions)
    const isAdmin = hasRole('Admin');
    const canManageUsers = hasPermission('Users.View');
    const canManageRoles = hasPermission('Roles.View');
    const canManageDepartments = hasPermission('Departments.View');
    const canManagePeriods = hasPermission('Periods.View');
    const canViewAuditLogs = hasPermission('AuditLogs.View');

    const canAddUsers = hasPermission('Users.Add');
    const canEditUsers = hasPermission('Users.Edit');
    // Deleting a user and granting a role are the same permission on the API:
    // handing out a role is how someone becomes an admin.
    const canDeleteUsers = hasPermission('Users.Delete');

    const canAddRoles = isAdmin && hasPermission('Roles.Add');
    const canEditRoles = isAdmin && hasPermission('Roles.Edit');
    const canDeleteRoles = isAdmin && hasPermission('Roles.Delete');

    const canAddDepartments = hasPermission('Departments.Add');
    const canEditDepartments = hasPermission('Departments.Edit');
    const canDeleteDepartments = hasPermission('Departments.Delete');
    // Choosing a manager searches people, so it needs both rights.
    const canPickDepartmentManager = canEditDepartments && hasPermission('Users.View');

    const canAddPeriods = isAdmin && hasPermission('Periods.Add');
    const canEditPeriods = isAdmin && hasPermission('Periods.Edit');
    const canDeletePeriods = isAdmin && hasPermission('Periods.Delete');
    // The same rule the sidebar uses to offer the link.
    const hasAccess = isAdmin || canOpenAdminPanel(hasPermission);
    const [isImportModalOpen, setIsImportModalOpen] = useState(false);

    const [users, setUsers] = useState([]);
    // Starts empty: fabricated roles would read as if they came from the API.
    const [roles, setRoles] = useState([]);
    const [departments, setDepartments] = useState([]);
    const [periods, setPeriods] = useState([]);
    // The user list is paged server-side; these mirror what the API returned.
    const [userSearch, setUserSearch] = useState('');
    const [userPage, setUserPage] = useState(1);
    const [userPaging, setUserPaging] = useState({ totalCount: 0, totalPages: 0 });

    // The audit log is paged server-side too, and filtered by action.
    const [auditLogs, setAuditLogs] = useState([]);
    const [auditSearch, setAuditSearch] = useState('');
    const [auditAction, setAuditAction] = useState('');
    const [auditPage, setAuditPage] = useState(1);
    const [auditPaging, setAuditPaging] = useState({ totalCount: 0, totalPages: 0 });
    const [loading, setLoading] = useState(true);
    const { notifySuccess, notifyError, confirm } = useFeedback();
    const guard = useFormGuard();
    const { t } = useI18n();
    // Opens on the first tab the caller can see; someone with only the audit
    // log would otherwise land on an empty Periods tab.
    const [activeTab, setActiveTab] = useState(
        canManageUsers ? 'users'
            : canManageRoles ? 'roles'
                : canManageDepartments ? 'departments'
                    : canManagePeriods ? 'periods'
                        : 'audit'
    );

    // Department modals
    const [isAddDeptModalOpen, setIsAddDeptModalOpen] = useState(false);
    const [isEditDeptModalOpen, setIsEditDeptModalOpen] = useState(false);
    const [newDepartment, setNewDepartment] = useState({ name: '' });
    const [editingDepartment, setEditingDepartment] = useState(null);

    // Period management
    const [isAddPeriodModalOpen, setIsAddPeriodModalOpen] = useState(false);
    const [isEditPeriodModalOpen, setIsEditPeriodModalOpen] = useState(false);
    const [newPeriod, setNewPeriod] = useState({ name: '', startDate: '', endDate: '', isCurrent: false });
    const [editingPeriod, setEditingPeriod] = useState(null);

    // Add user modal
    const [isAddUserModalOpen, setIsAddUserModalOpen] = useState(false);
    const [newUser, setNewUser] = useState({
        firstName: '',
        lastName: '',
        emailAddress: '',
        password: '',
        departmentID: null,
        roleId: null
    });

    // Edit user modal
    const [isEditUserModalOpen, setIsEditUserModalOpen] = useState(false);
    const [editingUser, setEditingUser] = useState(null);

    // Add role modal
    const [isAddRoleModalOpen, setIsAddRoleModalOpen] = useState(false);
    const [newRole, setNewRole] = useState({ name: '', permissions: [] });

    // Edit role modal
    const [isEditRoleModalOpen, setIsEditRoleModalOpen] = useState(false);
    const [editingRole, setEditingRole] = useState(null);

    const [submitting, setSubmitting] = useState(false);
    const [togglingUserId, setTogglingUserId] = useState(null);

    // Shown once, right after a reset: the API does not store the temporary
    // password in readable form and will not hand it over a second time.
    const [resetResult, setResetResult] = useState(null);
    const [resettingUserId, setResettingUserId] = useState(null);
    const [invitingUserId, setInvitingUserId] = useState(null);

    // Delete confirmation
    const [deleteConfirm, setDeleteConfirm] = useState({ show: false, type: null, id: null, name: '' });

    // System roles that cannot be deleted (but permissions can be edited)
    const SYSTEM_ROLES = ['Admin', 'Manager', 'User'];
    const isSystemRole = (role) => SYSTEM_ROLES.some(sr => sr.toLowerCase() === role.name?.toLowerCase());

    // A search change and a page reset are one action, so they happen together
    // where the search is typed rather than in an effect watching it.
    const changeUserSearch = (value) => {
        setUserSearch(value);
        setUserPage(1);
    };

    const changeAuditSearch = (value) => {
        setAuditSearch(value);
        setAuditPage(1);
    };

    const changeAuditAction = (value) => {
        setAuditAction(value);
        setAuditPage(1);
    };

    // The dialog picks its defaults when it opens, from whatever reference data
    // has arrived by then.
    const openAddUserModal = () => {
        const assignable = roles.filter(r => r.name !== 'Admin');

        setNewUser({
            firstName: '',
            lastName: '',
            emailAddress: '',
            password: '',
            departmentID: departments.length > 0 ? departments[0].id : null,
            roleId: assignable.length > 0 ? assignable[0].id : null
        });

        setIsAddUserModalOpen(true);
    };

    const fetchUsers = useCallback(async () => {

        try {
            if (MOCK_MODE) {
                const mockUsers = DEMO_USERS.map(u => ({
                    id: u.id,
                    firstName: u.firstName,
                    lastName: u.lastName,
                    emailAddress: u.email,
                    departmentName: u.departmentName,
                    isActive: true,
                    role: u.roles
                }));
                setUsers(mockUsers);
            } else {
                const result = await userService.getPage({ search: userSearch, page: userPage });
                setUsers(result.items);
                setUserPaging({ totalCount: result.totalCount, totalPages: result.totalPages });
            }
        } catch (err) {
            console.error('Error fetching users:', err);
            notifyError('admin.usersLoadFailed');
        } finally {
            setLoading(false);
        }
    }, [userSearch, userPage, notifyError]);

    const fetchAuditLogs = useCallback(async () => {
        try {
            const result = await auditLogService.getPage({
                action: auditAction,
                search: auditSearch,
                page: auditPage
            });
            setAuditLogs(result.items);
            setAuditPaging({ totalCount: result.totalCount, totalPages: result.totalPages });
        } catch (err) {
            console.error('Error fetching audit logs:', err);
            notifyError('admin.auditLoadFailed');
        }
    }, [auditAction, auditSearch, auditPage, notifyError]);

    const fetchPeriods = useCallback(async () => {
        try {
            setPeriods(await periodService.getAll());
        } catch (err) {
            console.error('Error fetching periods:', err);
            notifyError('admin.periodsLoadFailed');
        }
    }, [notifyError]);

    const reloadPeriods = async () => {
        await fetchPeriods();
        await refreshPeriods();
    };

    const handleAddPeriod = async (e) => {
        e.preventDefault();
        setSubmitting(true);

        try {
            await periodService.create(newPeriod);
            setNewPeriod({ name: '', startDate: '', endDate: '', isCurrent: false });
            setIsAddPeriodModalOpen(false);
            notifySuccess('admin.periodCreated');
            await reloadPeriods();
        } catch (err) {
            console.error('Error creating period:', err);
            notifyError(err.response?.data?.message || 'admin.periodCreateFailed');
        } finally {
            setSubmitting(false);
        }
    };

    const handleEditPeriod = (period) => {
        setEditingPeriod({
            ...period,
            startDate: period.startDate?.slice(0, 10) ?? '',
            endDate: period.endDate?.slice(0, 10) ?? ''
        });
        setIsEditPeriodModalOpen(true);
    };

    const handleUpdatePeriod = async (e) => {
        e.preventDefault();
        setSubmitting(true);

        try {
            await periodService.update(editingPeriod.id, editingPeriod);
            setIsEditPeriodModalOpen(false);
            setEditingPeriod(null);
            notifySuccess('admin.periodUpdated');
            await reloadPeriods();
        } catch (err) {
            console.error('Error updating period:', err);
            notifyError(err.response?.data?.message || 'admin.periodUpdateFailed');
        } finally {
            setSubmitting(false);
        }
    };

    const handleTogglePeriodClosed = async (period) => {
        const confirmed = await confirm(period.isClosed
            ? {
                title: t('admin.confirmReopenTitle', { period: period.name }),
                message: t('admin.confirmReopenMessage'),
                confirmLabel: t('admin.reopen')
            }
            : {
                title: t('admin.confirmCloseTitle', { period: period.name }),
                message: t('admin.confirmCloseMessage'),
                confirmLabel: t('admin.closePeriod'),
                danger: true
            });
        if (!confirmed) return;

        try {
            if (period.isClosed) {
                await periodService.reopen(period.id);
                notifySuccess('admin.periodReopened');
            } else {
                await periodService.close(period.id);
                notifySuccess('admin.periodClosed');
            }

            await reloadPeriods();
        } catch (err) {
            console.error('Error changing the period state:', err);
            notifyError(err.response?.data?.message || 'admin.periodStateFailed');
        }
    };

    const handleSetCurrentPeriod = async (id) => {
        try {
            await periodService.setCurrent(id);
            notifySuccess('admin.currentPeriodChanged');
            await reloadPeriods();
        } catch (err) {
            console.error('Error setting current period:', err);
            notifyError(err.response?.data?.message || 'admin.currentPeriodFailed');
        }
    };

    const handleDeletePeriod = async (period) => {
        const confirmed = await confirm({
            title: t('admin.confirmDeletePeriod', { period: period.name }),
            confirmLabel: t('common.delete'),
            danger: true
        });
        if (!confirmed) return;

        try {
            await periodService.delete(period.id);
            notifySuccess('admin.periodDeleted');
            await reloadPeriods();
        } catch (err) {
            console.error('Error deleting period:', err);
            notifyError(err.response?.data?.message || 'admin.periodDeleteFailed');
        }
    };

    const fetchRoles = useCallback(async () => {
        try {
            if (MOCK_MODE) {
                setRoles(MOCK_ROLES);
                return;
            }
            const result = await roleService.getAll();
            setRoles(result.data || result.Data || []);
        } catch (err) {
            console.error('Error fetching roles:', err);

            // An empty list and a message, not invented roles: editing or
            // deleting one of those would act on an id nobody chose.
            setRoles([]);
            notifyError('admin.rolesLoadFailed');
        }
    }, [notifyError]);

    const fetchDepartments = useCallback(async () => {
        try {
            if (MOCK_MODE) return;
            const result = await departmentService.getAll();
            setDepartments(result.data || result.Data || []);
        } catch (err) {
            console.error('Error fetching departments:', err);
            setDepartments([]);
            notifyError('admin.departmentsLoadFailed');
        }
    }, [notifyError]);

    // Reference data, fetched once. Each of these callbacks is stable, so this
    // runs on mount and not again.
    useEffect(() => {
        fetchRoles();
        fetchDepartments();
        fetchPeriods();
    }, [fetchRoles, fetchDepartments, fetchPeriods]);

    // fetchUsers changes with the search term and the page, so this covers both
    // the first load and every one after it. The first is immediate; the rest are
    // debounced, so typing does not fire a request per keystroke.
    const isFirstUserFetch = useRef(true);

    useEffect(() => {
        if (isFirstUserFetch.current) {
            isFirstUserFetch.current = false;
            fetchUsers();
            return undefined;
        }

        const timer = setTimeout(() => fetchUsers(), 300);
        return () => clearTimeout(timer);
    }, [fetchUsers]);

    // Only while the tab is open: nothing else on this page needs the log.
    useEffect(() => {
        if (activeTab !== 'audit') return undefined;

        const timer = setTimeout(() => fetchAuditLogs(), 300);
        return () => clearTimeout(timer);
    }, [activeTab, fetchAuditLogs]);

    // Get available roles for assignment (exclude Admin - only 1 admin allowed)
    const getAssignableRoles = () => {
        return roles.filter(r => r.name !== 'Admin');
    };

    // Get default role ID (first non-Admin role)
    const getDefaultRoleId = () => {
        const assignable = getAssignableRoles();
        return assignable.length > 0 ? assignable[0].id : null;
    };

    const handleAddUser = async (e) => {
        e.preventDefault();
        setSubmitting(true);

        try {
            if (MOCK_MODE) {
                const selectedRole = roles.find(r => r.id === newUser.roleId);
                const newMockUser = {
                    id: Date.now(),
                    firstName: newUser.firstName,
                    lastName: newUser.lastName,
                    emailAddress: newUser.emailAddress,
                    departmentName: 'New Department',
                    isActive: true,
                    role: [selectedRole?.name || 'User']
                };
                setUsers([...users, newMockUser]);
                notifySuccess('admin.userCreated');
            } else {
                await userService.create(newUser);
                await fetchUsers();
                notifySuccess('admin.userCreated');
            }

            setNewUser({
                firstName: '',
                lastName: '',
                emailAddress: '',
                password: '',
                departmentID: departments.length > 0 ? departments[0].id : null,
                roleId: getDefaultRoleId()
            });
            setIsAddUserModalOpen(false);
        } catch (err) {
            console.error('Error creating user:', err);
            notifyError('admin.userCreateFailed');
        } finally {
            setSubmitting(false);
        }
    };

    const handleEditUser = (user) => {
        setEditingUser({
            ...user,
            firstName: user.firstName,
            lastName: user.lastName,
            emailAddress: user.emailAddress,
            departmentID: departments.find(d => d.name === user.departmentName)?.id || null,
            roleId: roles.find(r =>
                (Array.isArray(user.role) ? user.role : [user.role]).includes(r.name)
            )?.id || 3,
            isActive: user.isActive
        });
        setIsEditUserModalOpen(true);
    };

    const handleSaveUser = async (e) => {
        e.preventDefault();
        setSubmitting(true);

        try {
            if (MOCK_MODE) {
                const selectedRole = roles.find(r => r.id === editingUser.roleId);
                setUsers(users.map(u =>
                    u.id === editingUser.id
                        ? {
                            ...u,
                            isActive: editingUser.isActive,
                            role: [selectedRole?.name || 'User']
                        }
                        : u
                ));
                notifySuccess('admin.userUpdated');
            } else {
                await userService.update(editingUser.id, {
                    firstName: editingUser.firstName,
                    lastName: editingUser.lastName,
                    emailAddress: editingUser.emailAddress,
                    departmentID: editingUser.departmentID,
                    isActive: editingUser.isActive,
                    roleId: editingUser.roleId
                });
                await fetchUsers();
                notifySuccess('admin.userUpdated');
            }

            setIsEditUserModalOpen(false);
            setEditingUser(null);
        } catch (err) {
            console.error('Error updating user:', err);
            notifyError('admin.userUpdateFailed');
        } finally {
            setSubmitting(false);
        }
    };

    const handleToggleUserStatus = async (user) => {
        // Don't allow toggling self
        if (user.id === parseInt(getUserId())) {
            notifyError('admin.ownStatusLocked');
            return;
        }

        // Don't allow toggling other admins
        if (isAdminUser(user)) {
            notifyError('admin.adminStatusLocked');
            return;
        }

        setTogglingUserId(user.id);
        try {
            const newStatus = !user.isActive;
            const currentRoleId = roles.find(r =>
                (Array.isArray(user.role) ? user.role : [user.role]).includes(r.name)
            )?.id || 3;

            if (MOCK_MODE) {
                setUsers(users.map(u =>
                    u.id === user.id ? { ...u, isActive: newStatus } : u
                ));
            } else {
                await userService.update(user.id, {
                    isActive: newStatus,
                    roleId: currentRoleId
                });
                await fetchUsers();
            }
            notifySuccess(newStatus ? 'admin.userSetActive' : 'admin.userSetInactive');
        } catch (err) {
            console.error('Error toggling user status:', err);
            notifyError('admin.userStatusFailed');
        } finally {
            setTogglingUserId(null);
        }
    };

    const handleInviteUser = async (user) => {
        setInvitingUserId(user.id);
        try {
            const message = await userService.invite(user.id);
            notifySuccess(message || 'admin.inviteQueued');
            await fetchUsers();
        } catch (err) {
            notifyError(err.response?.data?.message || 'admin.inviteFailed');
        } finally {
            setInvitingUserId(null);
        }
    };

    const handleResetPassword = async (user) => {
        const name = `${user.firstName} ${user.lastName}`;

        const confirmed = await confirm({
            title: t('admin.confirmResetTitle', { name }),
            message: t('admin.confirmResetMessage'),
            confirmLabel: t('admin.resetPassword'),
            danger: true
        });
        if (!confirmed) return;

        setResettingUserId(user.id);

        try {
            const temporaryPassword = await userService.resetPassword(user.id);
            setResetResult({ name, email: user.emailAddress, temporaryPassword });
        } catch (err) {
            console.error('Error resetting password:', err);
            notifyError(err.response?.data?.message || 'admin.resetFailed');
        } finally {
            setResettingUserId(null);
        }
    };

    const handleDeleteUser = async (userId) => {
        // Check if trying to delete admin
        const userToDelete = users.find(u => u.id === userId);
        const userRoles = Array.isArray(userToDelete?.role) ? userToDelete.role : [userToDelete?.role];

        if (userRoles.includes('Admin')) {
            notifyError('admin.adminDeleteLocked');
            return;
        }

        setDeleteConfirm({
            show: true,
            type: 'user',
            id: userId,
            name: `${userToDelete?.firstName} ${userToDelete?.lastName}`
        });
    };

    const confirmDelete = async () => {
        const { type, id } = deleteConfirm;
        setDeleteConfirm({ show: false, type: null, id: null, name: '' });

        if (type === 'user') {
            try {
                if (MOCK_MODE) {
                    setUsers(users.filter(u => u.id !== id));
                    notifySuccess('admin.userDeleted');
                } else {
                    await userService.delete(id);
                    await fetchUsers();
                    notifySuccess('admin.userDeleted');
                }
            } catch (err) {
                console.error('Error deleting user:', err);
                notifyError('admin.userDeleteFailed');
            }
        } else if (type === 'role') {
            try {
                if (MOCK_MODE) {
                    setRoles(roles.filter(r => r.id !== id));
                    notifySuccess('admin.roleDeleted');
                } else {
                    await roleService.delete(id);
                    await fetchRoles();
                    notifySuccess('admin.roleDeleted');
                }
            } catch (err) {
                console.error('Error deleting role:', err);
                notifyError(err.response?.data?.message || 'admin.roleDeleteFailed');
            }
        } else if (type === 'department') {
            try {
                await departmentService.delete(id);
                await fetchDepartments();
                notifySuccess('admin.departmentDeleted');
            } catch (err) {
                console.error('Error deleting department:', err);
                notifyError(err.response?.data?.message || 'admin.departmentDeleteFailed');
            }
        }
    };

    const handleAddRole = async (e) => {
        e.preventDefault();

        // Don't allow creating Admin role
        if (newRole.name.trim().toLowerCase() === 'admin') {
            notifyError('admin.adminRoleCreateLocked');
            return;
        }

        setSubmitting(true);

        try {
            if (MOCK_MODE) {
                const newMockRole = {
                    id: Date.now(),
                    name: newRole.name
                };
                setRoles([...roles, newMockRole]);
                notifySuccess('admin.roleCreated');
            } else {
                await roleService.create(newRole);
                await fetchRoles();
                notifySuccess('admin.roleCreated');
            }

            setNewRole({ name: '', permissions: [] });
            setIsAddRoleModalOpen(false);
        } catch (err) {
            console.error('Error creating role:', err);
            notifyError('admin.roleCreateFailed');
        } finally {
            setSubmitting(false);
        }
    };

    const handleEditRole = (role) => {
        // Ensure permissions is always an array
        let permissions = role.permissions || [];
        if (typeof permissions === 'string') {
            permissions = permissions.split(',').map(p => p.trim()).filter(Boolean);
        }
        setEditingRole({ ...role, permissions });
        setIsEditRoleModalOpen(true);
    };

    const handleSaveRole = async (e) => {
        e.preventDefault();

        // Don't allow renaming to Admin
        if (editingRole.name.trim().toLowerCase() === 'admin' && roles.find(r => r.id === editingRole.id)?.name !== 'Admin') {
            notifyError('admin.adminRoleRenameLocked');
            return;
        }

        setSubmitting(true);

        try {
            if (MOCK_MODE) {
                setRoles(roles.map(r => r.id === editingRole.id ? editingRole : r));
                notifySuccess('admin.roleUpdated');
            } else {
                await roleService.update(editingRole.id, { name: editingRole.name, permissions: editingRole.permissions });
                await fetchRoles();
                notifySuccess('admin.roleUpdated');
            }

            setIsEditRoleModalOpen(false);
            setEditingRole(null);
        } catch (err) {
            console.error('Error updating role:', err);
            notifyError('admin.roleUpdateFailed');
        } finally {
            setSubmitting(false);
        }
    };

    const handleDeleteRole = async (roleId) => {
        const roleToDelete = roles.find(r => r.id === roleId);

        setDeleteConfirm({
            show: true,
            type: 'role',
            id: roleId,
            // The dialog names the role the way the screen does; the id is
            // what the deletion acts on.
            name: roleToDelete ? roleName(t, roleToDelete.name) : ''
        });
    };

    // ===== DEPARTMENT HANDLERS =====
    const handleAddDepartment = async (e) => {
        e.preventDefault();
        setSubmitting(true);
        try {
            await departmentService.create({ name: newDepartment.name });
            await fetchDepartments();
            notifySuccess('admin.departmentAdded');
            setIsAddDeptModalOpen(false);
            setNewDepartment({ name: '' });
        } catch (err) {
            console.error('Error adding department:', err);
            notifyError(err.response?.data?.message || 'admin.departmentAddFailed');
        } finally {
            setSubmitting(false);
        }
    };

    const handleEditDepartment = (dept) => {
        const manager = dept.departmentManagerId
            ? { id: dept.departmentManagerId, name: dept.departmentManagerName || `#${dept.departmentManagerId}` }
            : null;
        setEditingDepartment({ ...dept, manager, originalName: dept.name });
        setIsEditDeptModalOpen(true);
    };

    const handleSaveDepartment = async (e) => {
        e.preventDefault();
        setSubmitting(true);
        try {
            let message = 'admin.departmentUpdated';
            if (editingDepartment.name !== editingDepartment.originalName) {
                await departmentService.update(editingDepartment.id, { name: editingDepartment.name });
            }
            const managerId = editingDepartment.manager?.id ?? null;
            if (canPickDepartmentManager && managerId !== (editingDepartment.departmentManagerId ?? null)) {
                // Says when the person still needs the Manager role to set objectives.
                const result = await departmentService.setManager(editingDepartment.id, managerId);
                message = result?.message || message;
            }
            await fetchDepartments();
            notifySuccess(message);
            setIsEditDeptModalOpen(false);
            setEditingDepartment(null);
        } catch (err) {
            console.error('Error updating department:', err);
            notifyError(err.response?.data?.message || 'admin.departmentUpdateFailed');
        } finally {
            setSubmitting(false);
        }
    };

    const handleDeleteDepartment = async (deptId) => {
        const deptToDelete = departments.find(d => d.id === deptId);
        setDeleteConfirm({
            show: true,
            type: 'department',
            id: deptId,
            name: deptToDelete?.name ?? ''
        });
    };

    // Check if current user is admin
    // Check if user is the admin user (for disabling actions)
    const isAdminUser = (user) => {
        const userRoles = Array.isArray(user.role) ? user.role : [user.role];
        return userRoles.includes('Admin');
    };

    if (!hasAccess) {
        return (
            <div className="admin-page animate-fadeIn">
                <div className="access-denied card">
                    <Shield size={64} />
                    <h2>{t('admin.accessDeniedTitle')}</h2>
                    <p>{t('admin.accessDeniedBody')}</p>
                </div>
            </div>
        );
    }

    if (loading) {
        return (
            <div className="loader-container">
                <div className="loader"></div>
            </div>
        );
    }

    return (
        <div className="admin-page animate-fadeIn">
            {/* Page Header */}
            <div className="page-header">
                <div className="page-title-row">
                    <h1 className="page-title">
                        <Shield size={32} className="title-icon" />
                        {t('admin.title')}
                    </h1>
                    <button
                        className="btn btn-secondary"
                        onClick={fetchUsers}
                    >
                        <RefreshCw size={18} />
                        {t('common.refresh')}
                    </button>
                </div>
                <p className="page-subtitle">{t('admin.subtitle')}</p>
            </div>

            {/* Tabs */}
            <div className="admin-tabs">
                {canManageUsers && (
                    <button
                        className={`tab-btn ${activeTab === 'users' ? 'active' : ''}`}
                        onClick={() => setActiveTab('users')}
                    >
                        <Users size={18} />
                        {t('admin.tabUsers', { count: userPaging.totalCount })}
                    </button>
                )}
                {canManageRoles && (
                    <button
                        className={`tab-btn ${activeTab === 'roles' ? 'active' : ''}`}
                        onClick={() => setActiveTab('roles')}
                    >
                        <Shield size={18} />
                        {t('admin.tabRoles', { count: roles.length })}
                    </button>
                )}
                {canManageDepartments && (
                    <button
                        className={`tab-btn ${activeTab === 'departments' ? 'active' : ''}`}
                        onClick={() => setActiveTab('departments')}
                    >
                        <Building2 size={18} />
                        {t('admin.tabDepartments', { count: departments.length })}
                    </button>
                )}
                {canManagePeriods && (
                    <button
                        className={`tab-btn ${activeTab === 'periods' ? 'active' : ''}`}
                        onClick={() => setActiveTab('periods')}
                    >
                        <CalendarRange size={18} />
                        {t('admin.tabPeriods', { count: periods.length })}
                    </button>
                )}
                {isAdmin && (
                    <button
                        className={`tab-btn ${activeTab === 'companies' ? 'active' : ''}`}
                        onClick={() => setActiveTab('companies')}
                    >
                        <Building size={18} />
                        {t('admin.tabCompanies')}
                    </button>
                )}
                {canViewAuditLogs && (
                    <button
                        className={`tab-btn ${activeTab === 'audit' ? 'active' : ''}`}
                        onClick={() => setActiveTab('audit')}
                    >
                        <ScrollText size={18} />
                        {t('admin.tabAudit')}
                    </button>
                )}
            </div>

            {/* Users Tab */}
            {activeTab === 'users' && canManageUsers && (
                <div className="admin-section">
                    <div className="section-header">
                        <h3>{t('admin.userManagement')}</h3>
                        <div className="section-header-actions">
                            <label className="search-box">
                                <Search size={16} />
                                <input
                                    type="search"
                                    className="search-input"
                                    placeholder={t('admin.searchUsers')}
                                    value={userSearch}
                                    onChange={(e) => changeUserSearch(e.target.value)}
                                />
                            </label>
                            {canAddUsers && (
                                <button
                                    className="btn btn-secondary"
                                    onClick={() => setIsImportModalOpen(true)}
                                >
                                    <FileSpreadsheet size={18} />
                                    {t('admin.importUsers')}
                                </button>
                            )}
                            {canAddUsers && (
                                <button
                                    className="btn btn-primary"
                                    onClick={openAddUserModal}
                                >
                                    <UserPlus size={18} />
                                    {t('admin.addUser')}
                                </button>
                            )}
                        </div>
                    </div>

                    <div className="users-table-container">
                        <table className="users-table">
                            <thead>
                                <tr>
                                    <th>{t('admin.colId')}</th>
                                    <th>{t('admin.colFullName')}</th>
                                    <th>{t('admin.colEmail')}</th>
                                    {isAdmin && <th>{t('admin.colCompany')}</th>}
                                    <th>{t('admin.colDepartment')}</th>
                                    <th>{t('admin.colRoles')}</th>
                                    <th>{t('admin.colStatus')}</th>
                                    <th>{t('admin.colActions')}</th>
                                </tr>
                            </thead>
                            <tbody>
                                {users.map((user) => (
                                    <tr key={user.id} className={!user.isActive ? 'user-inactive-row' : ''}>
                                        <td>{user.id}</td>
                                        <td>{user.firstName} {user.lastName}</td>
                                        <td>{user.emailAddress}</td>
                                        {isAdmin && <td>{user.companyName || '-'}</td>}
                                        <td>{user.departmentName || '-'}</td>
                                        <td>
                                            <div className="role-badges">
                                                {(Array.isArray(user.role) ? user.role : (user.role ? user.role.split(',') : [])).map((r, i) => {
                                                    const assigned = r?.trim();
                                                    if (!assigned) return null;
                                                    return (
                                                        <span key={i} className={`role-badge role-${assigned.toLowerCase()}`}>
                                                            {roleName(t, assigned)}
                                                        </span>
                                                    );
                                                })}
                                            </div>
                                        </td>
                                        <td>
                                            <span className={`status-badge ${user.isActive ? 'active' : 'inactive'}`}>
                                                {user.isActive ? t('admin.active') : t('admin.inactive')}
                                            </span>
                                            {user.inviteStatus === 'pending' && (
                                                <span className="status-badge invite-pending" title={t('admin.invitePendingHint')}>
                                                    {t('admin.invitePending')}
                                                </span>
                                            )}
                                            {user.inviteStatus === 'failed' && (
                                                <span className="status-badge invite-failed" title={t('admin.inviteFailedHint')}>
                                                    {t('admin.inviteFailedBadge')}
                                                </span>
                                            )}
                                        </td>
                                        <td>
                                            <div className="admin-user-actions">
                                                <button
                                                    className={`btn btn-sm btn-ghost ${user.isActive ? 'btn-status-active' : 'btn-status-inactive'}`}
                                                    title={user.isActive ? t('admin.deactivate') : t('admin.activate')}
                                                    onClick={() => handleToggleUserStatus(user)}
                                                    hidden={!canEditUsers}
                                                    disabled={user.id === parseInt(getUserId()) || isAdminUser(user) || togglingUserId === user.id}
                                                >
                                                    {togglingUserId === user.id ? <RefreshCw size={16} className="spin" /> : (user.isActive ? <ToggleRight size={16} /> : <ToggleLeft size={16} />)}
                                                    <span>
                                                        {togglingUserId === user.id
                                                            ? '...'
                                                            : (user.isActive ? t('admin.inactive') : t('admin.active'))}
                                                    </span>
                                                </button>
                                                <button
                                                    className="btn btn-sm btn-ghost"
                                                    title={t('common.edit')}
                                                    onClick={() => handleEditUser(user)}
                                                    hidden={!canEditUsers}
                                                    disabled={isAdminUser(user)}
                                                >
                                                    <Edit2 size={16} />
                                                    <span>{t('common.edit')}</span>
                                                </button>
                                                <button
                                                    className="btn btn-sm btn-ghost"
                                                    title={t('admin.resetPasswordTooltip')}
                                                    onClick={() => handleResetPassword(user)}
                                                    hidden={!canEditUsers}
                                                    disabled={resettingUserId === user.id}
                                                >
                                                    <KeyRound size={16} />
                                                    <span>
                                                        {resettingUserId === user.id ? '...' : t('admin.reset')}
                                                    </span>
                                                </button>
                                                <button
                                                    className="btn btn-sm btn-ghost"
                                                    title={t('admin.inviteTooltip')}
                                                    onClick={() => handleInviteUser(user)}
                                                    hidden={!canEditUsers}
                                                    disabled={!user.isActive || invitingUserId === user.id}
                                                >
                                                    <Mail size={16} />
                                                    <span>
                                                        {invitingUserId === user.id ? '...' : t('admin.invite')}
                                                    </span>
                                                </button>
                                                <button
                                                    className="btn btn-sm btn-ghost btn-danger"
                                                    title={t('common.delete')}
                                                    onClick={() => handleDeleteUser(user.id)}
                                                    hidden={!canDeleteUsers}
                                                    disabled={user.id === parseInt(getUserId()) || isAdminUser(user)}
                                                >
                                                    <Trash2 size={16} />
                                                    <span>{t('common.delete')}</span>
                                                </button>
                                            </div>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>

                    {userPaging.totalPages > 1 && (
                        <div className="pager">
                            <button
                                className="btn btn-sm btn-ghost"
                                onClick={() => setUserPage((page) => Math.max(page - 1, 1))}
                                disabled={userPage <= 1}
                            >
                                <ChevronLeft size={16} />
                                {t('admin.previous')}
                            </button>
                            <span className="pager-status">
                                {t('admin.pagerUsers', {
                                    page: userPage,
                                    pages: userPaging.totalPages,
                                    count: userPaging.totalCount
                                })}
                            </span>
                            <button
                                className="btn btn-sm btn-ghost"
                                onClick={() => setUserPage((page) => Math.min(page + 1, userPaging.totalPages))}
                                disabled={userPage >= userPaging.totalPages}
                            >
                                {t('admin.next')}
                                <ChevronRight size={16} />
                            </button>
                        </div>
                    )}
                </div>
            )}

            {/* Companies Tab */}
            {activeTab === 'companies' && isAdmin && <CompaniesTab />}

            {/* Roles Tab */}
            {activeTab === 'roles' && canManageRoles && (
                <div className="admin-section">
                    <div className="section-header">
                        <h3>{t('admin.roleManagement')}</h3>
                        <button
                            className="btn btn-primary"
                            onClick={() => setIsAddRoleModalOpen(true)}
                            hidden={!canAddRoles}
                        >
                            <Plus size={18} />
                            {t('admin.addRole')}
                        </button>
                    </div>

                    <div className="roles-grid">
                        {roles.map((role) => (
                            <div key={role.id} className="role-card card">
                                <div className="role-card-header">
                                    <Shield size={24} className={`role-icon role-${role.name.toLowerCase()}`} />
                                    <div className="role-info">
                                        <h4>{roleName(t, role.name)}</h4>
                                        <span className="role-id">{t('admin.roleId', { id: role.id })}</span>
                                    </div>
                                </div>
                                <div className="role-description">
                                    {role.name === 'Admin' && t('admin.roleDescAdmin')}
                                    {role.name === 'Manager' && t('admin.roleDescManager')}
                                    {role.name === 'User' && t('admin.roleDescUser')}
                                    {!['Admin', 'Manager', 'User'].includes(role.name) && t('admin.roleDescCustom')}
                                </div>
                                <div className="role-permissions-preview">
                                    <small>
                                        {t('admin.permissionCount', {
                                            count: role.permissions ? role.permissions.length : 0
                                        })}
                                    </small>
                                </div>
                                <div className="role-actions">
                                    <button
                                        className="btn btn-sm btn-ghost"
                                        title={t('admin.editPermissions')}
                                        onClick={() => handleEditRole(role)}
                                        hidden={!canEditRoles}
                                    >
                                        <Edit2 size={14} />
                                        {t('common.edit')}
                                    </button>
                                    <button
                                        className="btn btn-sm btn-ghost btn-danger"
                                        title={isSystemRole(role)
                                            ? t('admin.systemRoleLocked', { role: roleName(t, role.name) })
                                            : t('common.delete')}
                                        onClick={() => handleDeleteRole(role.id)}
                                        hidden={!canDeleteRoles}
                                        disabled={isSystemRole(role)}
                                    >
                                        <Trash2 size={14} />
                                        {t('common.delete')}
                                    </button>
                                </div>
                            </div>
                        ))}
                    </div>
                </div>
            )}

            {/* Departments Tab */}
            {activeTab === 'departments' && canManageDepartments && (
                <div className="admin-section">
                    <div className="section-header">
                        <h3>{t('admin.departmentManagement')}</h3>
                        <button
                            className="btn btn-primary"
                            onClick={() => setIsAddDeptModalOpen(true)}
                            hidden={!canAddDepartments}
                        >
                            <Plus size={18} />
                            {t('admin.addDepartment')}
                        </button>
                    </div>

                    <div className="table-container card">
                        <table className="admin-table">
                            <thead>
                                <tr>
                                    <th>{t('admin.colId')}</th>
                                    <th>{t('admin.colName')}</th>
                                    <th>{t('admin.colDepartmentManager')}</th>
                                    <th>{t('admin.colActions')}</th>
                                </tr>
                            </thead>
                            <tbody>
                                {departments.map((dept) => (
                                    <tr key={dept.id}>
                                        <td>{dept.id}</td>
                                        <td><strong>{dept.name}</strong></td>
                                        <td>{dept.departmentManagerName || <span className="muted">{t('admin.departmentManagerNone')}</span>}</td>
                                        <td>
                                            <div className="admin-user-actions">
                                                <button
                                                    className="btn btn-sm btn-ghost"
                                                    title={t('common.edit')}
                                                    onClick={() => handleEditDepartment(dept)}
                                                    hidden={!canEditDepartments}
                                                >
                                                    <Edit2 size={16} />
                                                    <span>{t('common.edit')}</span>
                                                </button>
                                                <button
                                                    className="btn btn-sm btn-ghost btn-danger"
                                                    title={t('common.delete')}
                                                    onClick={() => handleDeleteDepartment(dept.id)}
                                                    hidden={!canDeleteDepartments}
                                                >
                                                    <Trash2 size={16} />
                                                    <span>{t('common.delete')}</span>
                                                </button>
                                            </div>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                </div>
            )}

            {/* Periods Tab */}
            {activeTab === 'periods' && canManagePeriods && (
                <div className="admin-section">
                    <div className="section-header">
                        <h3>{t('admin.periodManagement')}</h3>
                        <button
                            className="btn btn-primary"
                            onClick={() => setIsAddPeriodModalOpen(true)}
                            hidden={!canAddPeriods}
                        >
                            <Plus size={18} />
                            {t('admin.addPeriod')}
                        </button>
                    </div>

                    <div className="table-container card">
                        <table className="admin-table">
                            <thead>
                                <tr>
                                    <th>{t('admin.colName')}</th>
                                    <th>{t('admin.colStart')}</th>
                                    <th>{t('admin.colEnd')}</th>
                                    <th>{t('admin.colStatus')}</th>
                                    <th>{t('admin.colActions')}</th>
                                </tr>
                            </thead>
                            <tbody>
                                {periods.map((period) => (
                                    <tr key={period.id}>
                                        <td><strong>{period.name}</strong></td>
                                        <td>{period.startDate?.slice(0, 10)}</td>
                                        <td>{period.endDate?.slice(0, 10)}</td>
                                        <td>
                                            {period.isCurrent ? (
                                                <span className="status-badge active">{t('admin.periodCurrent')}</span>
                                            ) : period.isClosed ? (
                                                <span className="status-badge inactive">{t('admin.periodClosedBadge')}</span>
                                            ) : (
                                                <span className="status-badge">{t('admin.periodOpen')}</span>
                                            )}
                                        </td>
                                        <td>
                                            <div className="admin-user-actions">
                                                {!period.isCurrent && (
                                                    <button
                                                        className="btn btn-sm btn-ghost"
                                                        title={t('admin.setCurrentTooltip')}
                                                        onClick={() => handleSetCurrentPeriod(period.id)}
                                                        hidden={!canEditPeriods}
                                                    >
                                                        <CalendarCheck size={16} />
                                                        <span>{t('admin.setCurrent')}</span>
                                                    </button>
                                                )}
                                                {!period.isCurrent && (
                                                    <button
                                                        className="btn btn-sm btn-ghost"
                                                        title={period.isClosed
                                                            ? t('admin.reopenTooltip')
                                                            : t('admin.closeTooltip')}
                                                        onClick={() => handleTogglePeriodClosed(period)}
                                                        hidden={!canEditPeriods}
                                                    >
                                                        {period.isClosed ? <LockOpen size={16} /> : <Lock size={16} />}
                                                        <span>
                                                            {period.isClosed ? t('admin.reopen') : t('admin.close')}
                                                        </span>
                                                    </button>
                                                )}
                                                <button
                                                    className="btn btn-sm btn-ghost"
                                                    title={t('common.edit')}
                                                    onClick={() => handleEditPeriod(period)}
                                                    hidden={!canEditPeriods}
                                                >
                                                    <Edit2 size={16} />
                                                    <span>{t('common.edit')}</span>
                                                </button>
                                                <button
                                                    className="btn btn-sm btn-ghost btn-danger"
                                                    title={t('common.delete')}
                                                    onClick={() => handleDeletePeriod(period)}
                                                    hidden={!canDeletePeriods}
                                                    disabled={period.isCurrent}
                                                >
                                                    <Trash2 size={16} />
                                                    <span>{t('common.delete')}</span>
                                                </button>
                                            </div>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                </div>
            )}

            {/* Audit Log Tab */}
            {activeTab === 'audit' && canViewAuditLogs && (
                <div className="admin-section">
                    <div className="section-header">
                        <h3>{t('admin.auditLog')}</h3>
                        <div className="section-header-actions">
                            <select
                                className="form-input audit-action-filter"
                                value={auditAction}
                                onChange={(e) => changeAuditAction(e.target.value)}
                            >
                                <option value="">{t('admin.allActions')}</option>
                                {AUDIT_ACTIONS.map((action) => (
                                    <option key={action} value={action}>
                                        {t(`admin.auditActions.${action}`)}
                                    </option>
                                ))}
                            </select>
                            <label className="search-box">
                                <Search size={16} />
                                <input
                                    type="search"
                                    className="search-input"
                                    placeholder={t('admin.searchAudit')}
                                    value={auditSearch}
                                    onChange={(e) => changeAuditSearch(e.target.value)}
                                />
                            </label>
                        </div>
                    </div>

                    <div className="table-container card">
                        <table className="admin-table">
                            <thead>
                                <tr>
                                    <th>{t('admin.colWhen')}</th>
                                    <th>{t('admin.colWho')}</th>
                                    <th>{t('admin.colAction')}</th>
                                    <th>{t('admin.colWhatHappened')}</th>
                                </tr>
                            </thead>
                            <tbody>
                                {auditLogs.map((entry) => (
                                    <tr key={entry.id}>
                                        <td className="audit-when">
                                            {new Date(entry.createdDate).toLocaleString()}
                                        </td>
                                        <td>{entry.actorEmail || t('admin.systemActor')}</td>
                                        <td><span className="audit-action">{entry.actionName}</span></td>
                                        <td>{entry.summary}</td>
                                    </tr>
                                ))}
                                {auditLogs.length === 0 && (
                                    <tr>
                                        <td colSpan={4} className="audit-empty">{t('admin.auditEmpty')}</td>
                                    </tr>
                                )}
                            </tbody>
                        </table>
                    </div>

                    {auditPaging.totalPages > 1 && (
                        <div className="pager">
                            <button
                                className="btn btn-sm btn-ghost"
                                onClick={() => setAuditPage((page) => Math.max(page - 1, 1))}
                                disabled={auditPage <= 1}
                            >
                                <ChevronLeft size={16} />
                                {t('admin.previous')}
                            </button>
                            <span className="pager-status">
                                {t('admin.pagerAudit', {
                                    page: auditPage,
                                    pages: auditPaging.totalPages,
                                    count: auditPaging.totalCount
                                })}
                            </span>
                            <button
                                className="btn btn-sm btn-ghost"
                                onClick={() => setAuditPage((page) => Math.min(page + 1, auditPaging.totalPages))}
                                disabled={auditPage >= auditPaging.totalPages}
                            >
                                {t('admin.next')}
                                <ChevronRight size={16} />
                            </button>
                        </div>
                    )}
                </div>
            )}

            {/* Add Period Modal */}
            {isAddPeriodModalOpen && (
                <div className="modal-overlay" onClick={() => setIsAddPeriodModalOpen(false)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>{t('admin.addPeriodTitle')}</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsAddPeriodModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form noValidate onSubmit={(e) => guard(e, handleAddPeriod)}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">{t('admin.colName')}</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        placeholder={t('admin.namePlaceholder')}
                                        value={newPeriod.name}
                                        onChange={(e) => setNewPeriod({ ...newPeriod, name: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-row">
                                    <div className="form-group">
                                        <label className="form-label">{t('admin.colStart')}</label>
                                        <input
                                            type="date"
                                            className="form-input"
                                            value={newPeriod.startDate}
                                            onChange={(e) => setNewPeriod({ ...newPeriod, startDate: e.target.value })}
                                            required
                                        />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label">{t('admin.colEnd')}</label>
                                        <input
                                            type="date"
                                            className="form-input"
                                            value={newPeriod.endDate}
                                            onChange={(e) => setNewPeriod({ ...newPeriod, endDate: e.target.value })}
                                            required
                                        />
                                    </div>
                                </div>
                                <label className="form-checkbox">
                                    <input
                                        type="checkbox"
                                        checked={newPeriod.isCurrent}
                                        onChange={(e) => setNewPeriod({ ...newPeriod, isCurrent: e.target.checked })}
                                    />
                                    <span>{t('admin.makeCurrent')}</span>
                                </label>
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsAddPeriodModalOpen(false)}
                                >
                                    {t('common.cancel')}
                                </button>
                                <button type="submit" className="btn btn-primary" disabled={submitting}>
                                    {submitting ? t('common.saving') : t('admin.createPeriod')}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {/* Edit Period Modal */}
            {isEditPeriodModalOpen && editingPeriod && (
                <div className="modal-overlay" onClick={() => setIsEditPeriodModalOpen(false)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>{t('admin.editPeriodTitle')}</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsEditPeriodModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form noValidate onSubmit={(e) => guard(e, handleUpdatePeriod)}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">{t('admin.colName')}</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        value={editingPeriod.name}
                                        onChange={(e) => setEditingPeriod({ ...editingPeriod, name: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-row">
                                    <div className="form-group">
                                        <label className="form-label">{t('admin.colStart')}</label>
                                        <input
                                            type="date"
                                            className="form-input"
                                            value={editingPeriod.startDate}
                                            onChange={(e) => setEditingPeriod({ ...editingPeriod, startDate: e.target.value })}
                                            required
                                        />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label">{t('admin.colEnd')}</label>
                                        <input
                                            type="date"
                                            className="form-input"
                                            value={editingPeriod.endDate}
                                            onChange={(e) => setEditingPeriod({ ...editingPeriod, endDate: e.target.value })}
                                            required
                                        />
                                    </div>
                                </div>
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsEditPeriodModalOpen(false)}
                                >
                                    {t('common.cancel')}
                                </button>
                                <button type="submit" className="btn btn-primary" disabled={submitting}>
                                    {submitting ? t('common.saving') : t('admin.saveChanges')}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {/* Temporary Password Modal */}
            {resetResult && (
                <div className="modal-overlay" onClick={() => setResetResult(null)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>{t('admin.tempPasswordTitle')}</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setResetResult(null)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <div className="modal-body">
                            <p className="form-hint">
                                {t('admin.tempPasswordHint', {
                                    name: resetResult.name,
                                    email: resetResult.email
                                })}
                            </p>
                            <div className="temporary-password">
                                <code>{resetResult.temporaryPassword}</code>
                                <button
                                    className="btn btn-sm btn-ghost"
                                    title={t('admin.copy')}
                                    onClick={() => navigator.clipboard?.writeText(resetResult.temporaryPassword)}
                                >
                                    <Copy size={16} />
                                    {t('admin.copy')}
                                </button>
                            </div>
                            <p className="form-hint">{t('admin.tempPasswordNote')}</p>
                        </div>
                        <div className="modal-footer">
                            <button className="btn btn-primary" onClick={() => setResetResult(null)}>
                                {t('admin.done')}
                            </button>
                        </div>
                    </div>
                </div>
            )}

            {/* Add User Modal */}
            {isAddUserModalOpen && (
                <div className="modal-overlay" onClick={() => setIsAddUserModalOpen(false)}>
                    <div className="modal-content modal-md" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>{t('admin.addUserTitle')}</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsAddUserModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form noValidate onSubmit={(e) => guard(e, handleAddUser)}>
                            <div className="modal-body">
                                <div className="form-row">
                                    <div className="form-group">
                                        <label className="form-label">{t('admin.firstName')}</label>
                                        <input
                                            type="text"
                                            className="form-input"
                                            placeholder={t('admin.firstNamePlaceholder')}
                                            value={newUser.firstName}
                                            onChange={(e) => setNewUser({ ...newUser, firstName: e.target.value })}
                                            required
                                        />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label">{t('admin.lastName')}</label>
                                        <input
                                            type="text"
                                            className="form-input"
                                            placeholder={t('admin.lastNamePlaceholder')}
                                            value={newUser.lastName}
                                            onChange={(e) => setNewUser({ ...newUser, lastName: e.target.value })}
                                            required
                                        />
                                    </div>
                                </div>
                                <div className="form-group">
                                    <label className="form-label">{t('admin.emailLabel')}</label>
                                    <input
                                        type="email"
                                        className="form-input"
                                        placeholder={t('admin.emailPlaceholder')}
                                        value={newUser.emailAddress}
                                        onChange={(e) => setNewUser({ ...newUser, emailAddress: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-group">
                                    <label className="form-label">{t('admin.passwordLabel')}</label>
                                    <input
                                        type="password"
                                        className="form-input"
                                        placeholder={t('admin.passwordPlaceholder')}
                                        value={newUser.password}
                                        onChange={(e) => setNewUser({ ...newUser, password: e.target.value })}
                                        required
                                        minLength={6}
                                    />
                                </div>
                                <div className="form-group">
                                    <label className="form-label">{t('admin.colDepartment')}</label>
                                    <select
                                        className="form-input"
                                        value={newUser.departmentID || ''}
                                        onChange={(e) => setNewUser({ ...newUser, departmentID: e.target.value ? parseInt(e.target.value) : null })}
                                        required
                                    >
                                        <option value="">{t('admin.selectDepartment')}</option>
                                        {departments.map((dept) => (
                                            <option key={dept.id} value={dept.id}>{dept.name}</option>
                                        ))}
                                    </select>
                                </div>
                                <div className="form-group">
                                    <label className="form-label">{t('admin.roleLabel')}</label>
                                    <select
                                        className="form-input"
                                        value={newUser.roleId || ''}
                                        onChange={(e) => setNewUser({ ...newUser, roleId: parseInt(e.target.value) })}
                                    >
                                        {getAssignableRoles().map((role) => (
                                            <option key={role.id} value={role.id}>
                                                {roleName(t, role.name)}
                                            </option>
                                        ))}
                                    </select>
                                    <span className="form-hint">{t('admin.adminRoleNotAssignable')}</span>
                                </div>
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsAddUserModalOpen(false)}
                                >
                                    {t('common.cancel')}
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    {submitting ? t('common.creating') : t('admin.createUser')}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {/* Edit User Modal */}
            {isEditUserModalOpen && editingUser && (
                <div className="modal-overlay" onClick={() => setIsEditUserModalOpen(false)}>
                    <div className="modal-content modal-md" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>{t('admin.editUserTitle')}</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsEditUserModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form noValidate onSubmit={(e) => guard(e, handleSaveUser)}>
                            <div className="modal-body">
                                <div className="form-row">
                                    <div className="form-group">
                                        <label className="form-label">{t('admin.firstName')}</label>
                                        <input
                                            type="text"
                                            className="form-input"
                                            value={editingUser.firstName}
                                            onChange={(e) => setEditingUser({ ...editingUser, firstName: e.target.value })}
                                            required
                                        />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label">{t('admin.lastName')}</label>
                                        <input
                                            type="text"
                                            className="form-input"
                                            value={editingUser.lastName}
                                            onChange={(e) => setEditingUser({ ...editingUser, lastName: e.target.value })}
                                            required
                                        />
                                    </div>
                                </div>
                                <div className="form-group">
                                    <label className="form-label">{t('admin.emailLabel')}</label>
                                    <input
                                        type="email"
                                        className="form-input"
                                        value={editingUser.emailAddress}
                                        onChange={(e) => setEditingUser({ ...editingUser, emailAddress: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-group">
                                    <label className="form-label">{t('admin.colDepartment')}</label>
                                    <select
                                        className="form-input"
                                        value={editingUser.departmentID || ''}
                                        onChange={(e) => setEditingUser({ ...editingUser, departmentID: e.target.value ? parseInt(e.target.value) : null })}
                                    >
                                        <option value="">{t('admin.selectDepartment')}</option>
                                        {departments.map((dept) => (
                                            <option key={dept.id} value={dept.id}>{dept.name}</option>
                                        ))}
                                    </select>
                                </div>

                                <div className="user-edit-info" style={{ marginBottom: '0.5rem', padding: '0.5rem', background: 'rgba(255,255,255,0.05)', borderRadius: '6px' }}>
                                    <small style={{ color: 'var(--text-secondary)' }}>
                                        {t('admin.userIdLabel', { id: editingUser.id })}
                                    </small>
                                </div>

                                <div className="form-group">
                                    <label className="form-label">{t('admin.roleLabel')}</label>
                                    <select
                                        className="form-input"
                                        value={editingUser.roleId}
                                        onChange={(e) => setEditingUser({ ...editingUser, roleId: parseInt(e.target.value) })}
                                    >
                                        {getAssignableRoles().map((role) => (
                                            <option key={role.id} value={role.id}>
                                                {roleName(t, role.name)}
                                            </option>
                                        ))}
                                    </select>
                                </div>

                                <div className="form-group">
                                    <label className="form-label">{t('admin.colStatus')}</label>
                                    <div className="toggle-wrapper">
                                        <label className="toggle">
                                            <input
                                                type="checkbox"
                                                checked={editingUser.isActive}
                                                onChange={(e) => setEditingUser({ ...editingUser, isActive: e.target.checked })}
                                            />
                                            <span className="toggle-slider"></span>
                                        </label>
                                        <span className="toggle-label">
                                            {editingUser.isActive ? t('admin.active') : t('admin.inactive')}
                                        </span>
                                    </div>
                                </div>
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsEditUserModalOpen(false)}
                                >
                                    {t('common.cancel')}
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    <Save size={16} />
                                    {submitting ? t('common.saving') : t('common.save')}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {/* Add Role Modal */}
            {isAddRoleModalOpen && (
                <div className="modal-overlay" onClick={() => setIsAddRoleModalOpen(false)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>{t('admin.addRoleTitle')}</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsAddRoleModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form noValidate onSubmit={(e) => guard(e, handleAddRole)}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">{t('admin.roleNameLabel')}</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        placeholder={t('admin.roleNamePlaceholder')}
                                        value={newRole.name}
                                        onChange={(e) => setNewRole({ ...newRole, name: e.target.value })}
                                        required
                                    />
                                    <span className="form-hint">{t('admin.adminRoleNote')}</span>
                                </div>
                                <div className="form-group">
                                    <label className="form-label">{t('admin.permissionsLabel')}</label>
                                    <div className="permissions-table-container">
                                        <table className="permissions-table">
                                            <thead>
                                                <tr>
                                                    <th>{t('admin.colModule')}</th>
                                                    {['View', 'Add', 'Edit', 'Delete'].map(action => {
                                                        const IconComp = ACTION_ICONS[action];
                                                        return (
                                                            <th key={action} className="perm-action-header">
                                                                <IconComp size={14} />
                                                                <span>{t(`admin.actions.${action}`)}</span>
                                                            </th>
                                                        );
                                                    })}
                                                </tr>
                                            </thead>
                                            <tbody>
                                                {PERMISSION_MODULES.map((mod) => (
                                                    <tr key={mod.id}>
                                                        <td className="perm-module-name">{t(`admin.modules.${mod.id}`)}</td>
                                                        {['View', 'Add', 'Edit', 'Delete'].map(action => {
                                                            const permId = `${mod.id}.${action}`;
                                                            const hasAction = mod.actions.includes(action);
                                                            return (
                                                                <td key={action} className="perm-action-cell">
                                                                    {hasAction ? (
                                                                        <input
                                                                            type="checkbox"
                                                                            className="perm-checkbox"
                                                                            checked={newRole.permissions.includes(permId)}
                                                                            onChange={(e) => {
                                                                                const newPermissions = e.target.checked
                                                                                    ? [...newRole.permissions, permId]
                                                                                    : newRole.permissions.filter(p => p !== permId);
                                                                                setNewRole({ ...newRole, permissions: newPermissions });
                                                                            }}
                                                                        />
                                                                    ) : (
                                                                        <span className="perm-na">—</span>
                                                                    )}
                                                                </td>
                                                            );
                                                        })}
                                                    </tr>
                                                ))}
                                            </tbody>
                                        </table>
                                    </div>
                                </div>
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsAddRoleModalOpen(false)}
                                >
                                    {t('common.cancel')}
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    {submitting ? t('common.creating') : t('admin.createRole')}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
            {/* Edit Role Modal */}
            {isEditRoleModalOpen && editingRole && (
                <div className="modal-overlay" onClick={() => setIsEditRoleModalOpen(false)}>
                    <div className="modal-content modal-md" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>{t('admin.editRoleTitle')}</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsEditRoleModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form noValidate onSubmit={(e) => guard(e, handleSaveRole)}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">{t('admin.roleNameLabel')}</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        placeholder={t('admin.roleNamePlaceholder')}
                                        value={editingRole.name}
                                        onChange={(e) => setEditingRole({ ...editingRole, name: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-group">
                                    <label className="form-label">{t('admin.permissionsLabel')}</label>
                                    <div className="permissions-table-container">
                                        <table className="permissions-table">
                                            <thead>
                                                <tr>
                                                    <th>{t('admin.colModule')}</th>
                                                    {['View', 'Add', 'Edit', 'Delete'].map(action => {
                                                        const IconComp = ACTION_ICONS[action];
                                                        return (
                                                            <th key={action} className="perm-action-header">
                                                                <IconComp size={14} />
                                                                <span>{t(`admin.actions.${action}`)}</span>
                                                            </th>
                                                        );
                                                    })}
                                                </tr>
                                            </thead>
                                            <tbody>
                                                {PERMISSION_MODULES.map((mod) => (
                                                    <tr key={mod.id}>
                                                        <td className="perm-module-name">{t(`admin.modules.${mod.id}`)}</td>
                                                        {['View', 'Add', 'Edit', 'Delete'].map(action => {
                                                            const permId = `${mod.id}.${action}`;
                                                            const hasAction = mod.actions.includes(action);
                                                            const currentPermissions = editingRole.permissions || [];
                                                            return (
                                                                <td key={action} className="perm-action-cell">
                                                                    {hasAction ? (
                                                                        <input
                                                                            type="checkbox"
                                                                            className="perm-checkbox"
                                                                            checked={currentPermissions.includes(permId)}
                                                                            onChange={(e) => {
                                                                                const newPermissions = e.target.checked
                                                                                    ? [...currentPermissions, permId]
                                                                                    : currentPermissions.filter(p => p !== permId);
                                                                                setEditingRole({ ...editingRole, permissions: newPermissions });
                                                                            }}
                                                                        />
                                                                    ) : (
                                                                        <span className="perm-na">—</span>
                                                                    )}
                                                                </td>
                                                            );
                                                        })}
                                                    </tr>
                                                ))}
                                            </tbody>
                                        </table>
                                    </div>
                                </div>
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsEditRoleModalOpen(false)}
                                >
                                    {t('common.cancel')}
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    <Save size={16} />
                                    {submitting ? t('common.saving') : t('common.save')}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {/* Add Department Modal */}
            {isImportModalOpen && (
                <UserImportModal
                    onClose={() => setIsImportModalOpen(false)}
                    onImported={fetchUsers}
                />
            )}

            {isAddDeptModalOpen && (
                <div className="modal-overlay" onClick={() => setIsAddDeptModalOpen(false)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>{t('admin.addDepartmentTitle')}</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsAddDeptModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form noValidate onSubmit={(e) => guard(e, handleAddDepartment)}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">{t('admin.departmentNameLabel')}</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        placeholder={t('admin.departmentNamePlaceholder')}
                                        value={newDepartment.name}
                                        onChange={(e) => setNewDepartment({ ...newDepartment, name: e.target.value })}
                                        required
                                    />
                                </div>
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsAddDeptModalOpen(false)}
                                >
                                    {t('common.cancel')}
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    {submitting ? t('common.creating') : t('admin.createDepartment')}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {/* Edit Department Modal */}
            {isEditDeptModalOpen && editingDepartment && (
                <div className="modal-overlay" onClick={() => setIsEditDeptModalOpen(false)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>{t('admin.editDepartmentTitle')}</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsEditDeptModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form noValidate onSubmit={(e) => guard(e, handleSaveDepartment)}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">{t('admin.departmentNameLabel')}</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        placeholder={t('admin.departmentNamePlaceholder')}
                                        value={editingDepartment.name}
                                        onChange={(e) => setEditingDepartment({ ...editingDepartment, name: e.target.value })}
                                        required
                                    />
                                </div>
                                {canPickDepartmentManager && (
                                    <div className="form-group">
                                        <label className="form-label">{t('admin.departmentManagerLabel')}</label>
                                        <DepartmentManagerPicker
                                            value={editingDepartment.manager}
                                            onChange={(manager) => setEditingDepartment({ ...editingDepartment, manager })}
                                        />
                                    </div>
                                )}
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsEditDeptModalOpen(false)}
                                >
                                    {t('common.cancel')}
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    <Save size={16} />
                                    {submitting ? t('common.saving') : t('common.save')}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {/* Delete Confirmation Modal */}
            {deleteConfirm.show && (
                <div className="modal-overlay" onClick={() => setDeleteConfirm({ show: false, type: null, id: null, name: '' })}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>{t('admin.confirmDeleteTitle')}</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setDeleteConfirm({ show: false, type: null, id: null, name: '' })}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <div className="modal-body">
                            <div style={{ textAlign: 'center', padding: '1rem 0' }}>
                                <AlertCircle size={48} style={{ color: 'var(--danger-500)', marginBottom: '1rem' }} />
                                <p style={{ fontSize: '1.1rem', marginBottom: '0.5rem' }}>
                                    {/* Three kinds of row reach this dialog, and a
                                        department is not a role. */}
                                    {t(`admin.confirmDelete${
                                        deleteConfirm.type === 'user' ? 'User'
                                            : deleteConfirm.type === 'department' ? 'Department'
                                                : 'Role'
                                    }`, { name: deleteConfirm.name })}
                                </p>
                                <p style={{ color: 'var(--text-secondary)', fontSize: '0.9rem' }}>
                                    {t('admin.cannotBeUndone')}
                                </p>
                            </div>
                        </div>
                        <div className="modal-footer">
                            <button
                                type="button"
                                className="btn btn-secondary"
                                onClick={() => setDeleteConfirm({ show: false, type: null, id: null, name: '' })}
                            >
                                {t('common.cancel')}
                            </button>
                            <button
                                type="button"
                                className="btn btn-primary"
                                style={{ background: 'var(--danger-500)' }}
                                onClick={confirmDelete}
                            >
                                <Trash2 size={16} />
                                {t('common.delete')}
                            </button>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
};

export default AdminPanel;
