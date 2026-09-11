/**
 * User, Role & Department Management Page (Admin Panel)
 * 
 * Admin-only page for managing users, roles and departments
 */

import { useState, useEffect, useRef, useCallback } from 'react';
import { useAuth } from '../../context/useAuth';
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
    Copy
} from 'lucide-react';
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
    'PasswordChanged'
];

// Mock role data
const MOCK_ROLES = [
    { id: 1, name: 'Admin' },
    { id: 2, name: 'Manager' },
    { id: 3, name: 'User' }
];

// Permission modules and actions - granular permission system
const PERMISSION_MODULES = [
    { id: 'Users', label: 'Users', actions: ['View', 'Add', 'Edit', 'Delete'] },
    { id: 'Roles', label: 'Roles', actions: ['View', 'Add', 'Edit', 'Delete'] },
    { id: 'Departments', label: 'Departments', actions: ['View', 'Add', 'Edit', 'Delete'] },
    { id: 'CompanyOKRs', label: 'Company OKRs', actions: ['View', 'Add', 'Edit', 'Delete'] },
    { id: 'TeamOKRs', label: 'Team OKRs', actions: ['View', 'Add', 'Edit', 'Delete'] },
    { id: 'Periods', label: 'Periods', actions: ['View', 'Add', 'Edit', 'Delete'] },
    { id: 'AuditLogs', label: 'Audit Log', actions: ['View'] },
    { id: 'OrganizationTree', label: 'Organization Tree', actions: ['View'] }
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

    const canAddRoles = hasPermission('Roles.Add');
    const canEditRoles = hasPermission('Roles.Edit');
    const canDeleteRoles = hasPermission('Roles.Delete');

    const canAddDepartments = hasPermission('Departments.Add');
    const canEditDepartments = hasPermission('Departments.Edit');
    const canDeleteDepartments = hasPermission('Departments.Delete');

    const canAddPeriods = hasPermission('Periods.Add');
    const canEditPeriods = hasPermission('Periods.Edit');
    const canDeletePeriods = hasPermission('Periods.Delete');
    // The same rule the sidebar uses to offer the link.
    const hasAccess = isAdmin || canOpenAdminPanel(hasPermission);

    const [users, setUsers] = useState([]);
    const [roles, setRoles] = useState(MOCK_ROLES);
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
    const [error, setError] = useState(null);
    const [successMessage, setSuccessMessage] = useState(null);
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

    // Auto-hide messages after 3 seconds
    useEffect(() => {
        if (successMessage) {
            const timer = setTimeout(() => setSuccessMessage(null), 3000);
            return () => clearTimeout(timer);
        }
    }, [successMessage]);

    useEffect(() => {
        if (error) {
            const timer = setTimeout(() => setError(null), 5000);
            return () => clearTimeout(timer);
        }
    }, [error]);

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
            setError('Error loading users.');
        } finally {
            setLoading(false);
        }
    }, [userSearch, userPage]);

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
            setError('Error loading the audit log.');
        }
    }, [auditAction, auditSearch, auditPage]);

    const fetchPeriods = useCallback(async () => {
        try {
            setPeriods(await periodService.getAll());
        } catch (err) {
            console.error('Error fetching periods:', err);
            setError('Error loading periods.');
        }
    }, []);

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
            setSuccessMessage('Period created.');
            await reloadPeriods();
        } catch (err) {
            console.error('Error creating period:', err);
            setError(err.response?.data?.message || 'Error creating period.');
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
            setSuccessMessage('Period updated.');
            await reloadPeriods();
        } catch (err) {
            console.error('Error updating period:', err);
            setError(err.response?.data?.message || 'Error updating period.');
        } finally {
            setSubmitting(false);
        }
    };

    const handleTogglePeriodClosed = async (period) => {
        if (period.isClosed
            ? !window.confirm(`Reopen ${period.name}? Its objectives become editable again.`)
            : !window.confirm(
                `Close ${period.name}? Everything in it stays readable and keeps reporting, ` +
                `but nothing can be changed until it is reopened.`)) return;

        try {
            if (period.isClosed) {
                await periodService.reopen(period.id);
                setSuccessMessage('Period reopened.');
            } else {
                await periodService.close(period.id);
                setSuccessMessage('Period closed.');
            }

            await reloadPeriods();
        } catch (err) {
            console.error('Error changing the period state:', err);
            setError(err.response?.data?.message || 'Error changing the period state.');
        }
    };

    const handleSetCurrentPeriod = async (id) => {
        try {
            await periodService.setCurrent(id);
            setSuccessMessage('Current period changed.');
            await reloadPeriods();
        } catch (err) {
            console.error('Error setting current period:', err);
            setError(err.response?.data?.message || 'Error setting current period.');
        }
    };

    const handleDeletePeriod = async (period) => {
        if (!window.confirm(`Delete the period ${period.name}?`)) return;

        try {
            await periodService.delete(period.id);
            setSuccessMessage('Period deleted.');
            await reloadPeriods();
        } catch (err) {
            console.error('Error deleting period:', err);
            setError(err.response?.data?.message || 'Error deleting period.');
        }
    };

    const fetchRoles = useCallback(async () => {
        try {
            if (MOCK_MODE) {
                // Keep default MOCK_ROLES
                return;
            }
            const result = await roleService.getAll();
            setRoles(result.data || result.Data || []);
        } catch (err) {
            console.error('Error fetching roles:', err);
            // Fallback to basic roles if API fails
            setRoles(MOCK_ROLES);
        }
    }, []);

    const fetchDepartments = useCallback(async () => {
        try {
            if (MOCK_MODE) return;
            const result = await departmentService.getAll();
            setDepartments(result.data || result.Data || []);
        } catch (err) {
            console.error('Error fetching departments:', err);
        }
    }, []);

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
                setSuccessMessage('User created successfully.');
            } else {
                await userService.create(newUser);
                await fetchUsers();
                setSuccessMessage('User successfully created.');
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
            setError('Error creating user.');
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
                setSuccessMessage('User successfully updated.');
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
                setSuccessMessage('User successfully updated.');
            }

            setIsEditUserModalOpen(false);
            setEditingUser(null);
        } catch (err) {
            console.error('Error updating user:', err);
            setError('Error updating user.');
        } finally {
            setSubmitting(false);
        }
    };

    const handleToggleUserStatus = async (user) => {
        // Don't allow toggling self
        if (user.id === parseInt(getUserId())) {
            setError('You cannot change your own status.');
            return;
        }

        // Don't allow toggling other admins
        if (isAdminUser(user)) {
            setError('Admin user status cannot be changed.');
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
            setSuccessMessage(`User status set to ${newStatus ? 'active' : 'inactive'}.`);
        } catch (err) {
            console.error('Error toggling user status:', err);
            setError('Error updating user status.');
        } finally {
            setTogglingUserId(null);
        }
    };

    const handleResetPassword = async (user) => {
        const name = `${user.firstName} ${user.lastName}`;

        if (!window.confirm(
            `Reset the password for ${name}? Their current password stops working ` +
            `immediately and every session they have is signed out.`
        )) return;

        setResettingUserId(user.id);
        setError(null);

        try {
            const temporaryPassword = await userService.resetPassword(user.id);
            setResetResult({ name, email: user.emailAddress, temporaryPassword });
        } catch (err) {
            console.error('Error resetting password:', err);
            setError(err.response?.data?.message || 'Error resetting the password.');
        } finally {
            setResettingUserId(null);
        }
    };

    const handleDeleteUser = async (userId) => {
        // Check if trying to delete admin
        const userToDelete = users.find(u => u.id === userId);
        const userRoles = Array.isArray(userToDelete?.role) ? userToDelete.role : [userToDelete?.role];

        if (userRoles.includes('Admin')) {
            setError('Admin user cannot be deleted.');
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
                    setSuccessMessage('User successfully deleted.');
                } else {
                    await userService.delete(id);
                    await fetchUsers();
                    setSuccessMessage('User successfully deleted.');
                }
            } catch (err) {
                console.error('Error deleting user:', err);
                setError('Error deleting user.');
            }
        } else if (type === 'role') {
            try {
                if (MOCK_MODE) {
                    setRoles(roles.filter(r => r.id !== id));
                    setSuccessMessage('Role successfully deleted.');
                } else {
                    await roleService.delete(id);
                    await fetchRoles();
                    setSuccessMessage('Role successfully deleted.');
                }
            } catch (err) {
                console.error('Error deleting role:', err);
                setError(err.response?.data?.message || 'Error deleting role.');
            }
        } else if (type === 'department') {
            try {
                await departmentService.delete(id);
                await fetchDepartments();
                setSuccessMessage('Department successfully deleted.');
            } catch (err) {
                console.error('Error deleting department:', err);
                setError(err.response?.data?.message || 'Error deleting department.');
            }
        }
    };

    const handleAddRole = async (e) => {
        e.preventDefault();

        // Don't allow creating Admin role
        if (newRole.name.trim().toLowerCase() === 'admin') {
            setError('Cannot create Admin role.');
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
                setSuccessMessage('Role successfully created.');
            } else {
                await roleService.create(newRole);
                await fetchRoles();
                setSuccessMessage('Role successfully created.');
            }

            setNewRole({ name: '', permissions: [] });
            setIsAddRoleModalOpen(false);
        } catch (err) {
            console.error('Error creating role:', err);
            setError('Error creating role.');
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
            setError('Cannot rename role to Admin.');
            return;
        }

        setSubmitting(true);

        try {
            if (MOCK_MODE) {
                setRoles(roles.map(r => r.id === editingRole.id ? editingRole : r));
                setSuccessMessage('Role successfully updated.');
            } else {
                await roleService.update(editingRole.id, { name: editingRole.name, permissions: editingRole.permissions });
                await fetchRoles();
                setSuccessMessage('Role successfully updated.');
            }

            setIsEditRoleModalOpen(false);
            setEditingRole(null);
        } catch (err) {
            console.error('Error updating role:', err);
            setError('Error updating role.');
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
            name: roleToDelete?.name || 'Role'
        });
    };

    // ===== DEPARTMENT HANDLERS =====
    const handleAddDepartment = async (e) => {
        e.preventDefault();
        setSubmitting(true);
        try {
            await departmentService.create({ name: newDepartment.name });
            await fetchDepartments();
            setSuccessMessage('Department successfully added.');
            setIsAddDeptModalOpen(false);
            setNewDepartment({ name: '' });
        } catch (err) {
            console.error('Error adding department:', err);
            setError(err.response?.data?.message || 'Error adding department.');
        } finally {
            setSubmitting(false);
        }
    };

    const handleEditDepartment = (dept) => {
        setEditingDepartment({ ...dept });
        setIsEditDeptModalOpen(true);
    };

    const handleSaveDepartment = async (e) => {
        e.preventDefault();
        setSubmitting(true);
        try {
            await departmentService.update(editingDepartment.id, { name: editingDepartment.name });
            await fetchDepartments();
            setSuccessMessage('Department successfully updated.');
            setIsEditDeptModalOpen(false);
            setEditingDepartment(null);
        } catch (err) {
            console.error('Error updating department:', err);
            setError(err.response?.data?.message || 'Error updating department.');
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
            name: deptToDelete?.name || 'Department'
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
                    <h2>Access Denied</h2>
                    <p>You do not have permission to access the Admin Panel.</p>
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
                        Admin Panel
                    </h1>
                    <button
                        className="btn btn-secondary"
                        onClick={fetchUsers}
                    >
                        <RefreshCw size={18} />
                        Refresh
                    </button>
                </div>
                <p className="page-subtitle">
                    Manage users, roles and departments
                </p>
            </div>

            {/* Success Message */}
            {successMessage && (
                <div className="success-message">
                    <Check size={20} />
                    <span>{successMessage}</span>
                    <button
                        className="btn btn-sm btn-ghost"
                        onClick={() => setSuccessMessage(null)}
                    >
                        <X size={16} />
                    </button>
                </div>
            )}

            {/* Error Message */}
            {error && (
                <div className="error-message">
                    <AlertCircle size={20} />
                    <span>{error}</span>
                    <button
                        className="btn btn-sm btn-ghost"
                        onClick={() => setError(null)}
                    >
                        <X size={16} />
                    </button>
                </div>
            )}

            {/* Tabs */}
            <div className="admin-tabs">
                {canManageUsers && (
                    <button
                        className={`tab-btn ${activeTab === 'users' ? 'active' : ''}`}
                        onClick={() => setActiveTab('users')}
                    >
                        <Users size={18} />
                        Users ({userPaging.totalCount})
                    </button>
                )}
                {canManageRoles && (
                    <button
                        className={`tab-btn ${activeTab === 'roles' ? 'active' : ''}`}
                        onClick={() => setActiveTab('roles')}
                    >
                        <Shield size={18} />
                        Roles ({roles.length})
                    </button>
                )}
                {canManageDepartments && (
                    <button
                        className={`tab-btn ${activeTab === 'departments' ? 'active' : ''}`}
                        onClick={() => setActiveTab('departments')}
                    >
                        <Building2 size={18} />
                        Departments ({departments.length})
                    </button>
                )}
                {canManagePeriods && (
                    <button
                        className={`tab-btn ${activeTab === 'periods' ? 'active' : ''}`}
                        onClick={() => setActiveTab('periods')}
                    >
                        <CalendarRange size={18} />
                        Periods ({periods.length})
                    </button>
                )}
                {canViewAuditLogs && (
                    <button
                        className={`tab-btn ${activeTab === 'audit' ? 'active' : ''}`}
                        onClick={() => setActiveTab('audit')}
                    >
                        <ScrollText size={18} />
                        Audit Log
                    </button>
                )}
            </div>

            {/* Users Tab */}
            {activeTab === 'users' && canManageUsers && (
                <div className="admin-section">
                    <div className="section-header">
                        <h3>User Management</h3>
                        <div className="section-header-actions">
                            <label className="search-box">
                                <Search size={16} />
                                <input
                                    type="search"
                                    className="search-input"
                                    placeholder="Search name, e-mail or department"
                                    value={userSearch}
                                    onChange={(e) => changeUserSearch(e.target.value)}
                                />
                            </label>
                            {canAddUsers && (
                                <button
                                    className="btn btn-primary"
                                    onClick={openAddUserModal}
                                >
                                    <UserPlus size={18} />
                                    Add User
                                </button>
                            )}
                        </div>
                    </div>

                    <div className="users-table-container">
                        <table className="users-table">
                            <thead>
                                <tr>
                                    <th>ID</th>
                                    <th>Full Name</th>
                                    <th>Email</th>
                                    <th>Department</th>
                                    <th>Roles</th>
                                    <th>Status</th>
                                    <th>Actions</th>
                                </tr>
                            </thead>
                            <tbody>
                                {users.map((user) => (
                                    <tr key={user.id} className={!user.isActive ? 'user-inactive-row' : ''}>
                                        <td>{user.id}</td>
                                        <td>{user.firstName} {user.lastName}</td>
                                        <td>{user.emailAddress}</td>
                                        <td>{user.departmentName || '-'}</td>
                                        <td>
                                            <div className="role-badges">
                                                {(Array.isArray(user.role) ? user.role : (user.role ? user.role.split(',') : [])).map((r, i) => {
                                                    const roleName = r?.trim();
                                                    if (!roleName) return null;
                                                    return (
                                                        <span key={i} className={`role-badge role-${roleName.toLowerCase()}`}>
                                                            {roleName}
                                                        </span>
                                                    );
                                                })}
                                            </div>
                                        </td>
                                        <td>
                                            <span className={`status-badge ${user.isActive ? 'active' : 'inactive'}`}>
                                                {user.isActive ? 'Active' : 'Inactive'}
                                            </span>
                                        </td>
                                        <td>
                                            <div className="admin-user-actions">
                                                <button
                                                    className={`btn btn-sm btn-ghost ${user.isActive ? 'btn-status-active' : 'btn-status-inactive'}`}
                                                    title={user.isActive ? 'Deactivate' : 'Activate'}
                                                    onClick={() => handleToggleUserStatus(user)}
                                                    hidden={!canEditUsers}
                                                    disabled={user.id === parseInt(getUserId()) || isAdminUser(user) || togglingUserId === user.id}
                                                >
                                                    {togglingUserId === user.id ? <RefreshCw size={16} className="spin" /> : (user.isActive ? <ToggleRight size={16} /> : <ToggleLeft size={16} />)}
                                                    <span>{togglingUserId === user.id ? '...' : (user.isActive ? 'Inactive' : 'Active')}</span>
                                                </button>
                                                <button
                                                    className="btn btn-sm btn-ghost"
                                                    title="Edit"
                                                    onClick={() => handleEditUser(user)}
                                                    hidden={!canEditUsers}
                                                    disabled={isAdminUser(user)}
                                                >
                                                    <Edit2 size={16} />
                                                    <span>Edit</span>
                                                </button>
                                                <button
                                                    className="btn btn-sm btn-ghost"
                                                    title="Reset password"
                                                    onClick={() => handleResetPassword(user)}
                                                    hidden={!canEditUsers}
                                                    disabled={resettingUserId === user.id}
                                                >
                                                    <KeyRound size={16} />
                                                    <span>{resettingUserId === user.id ? '...' : 'Reset'}</span>
                                                </button>
                                                <button
                                                    className="btn btn-sm btn-ghost btn-danger"
                                                    title="Delete"
                                                    onClick={() => handleDeleteUser(user.id)}
                                                    hidden={!canDeleteUsers}
                                                    disabled={user.id === parseInt(getUserId()) || isAdminUser(user)}
                                                >
                                                    <Trash2 size={16} />
                                                    <span>Delete</span>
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
                                Previous
                            </button>
                            <span className="pager-status">
                                Page {userPage} of {userPaging.totalPages} &middot; {userPaging.totalCount} users
                            </span>
                            <button
                                className="btn btn-sm btn-ghost"
                                onClick={() => setUserPage((page) => Math.min(page + 1, userPaging.totalPages))}
                                disabled={userPage >= userPaging.totalPages}
                            >
                                Next
                                <ChevronRight size={16} />
                            </button>
                        </div>
                    )}
                </div>
            )}

            {/* Roles Tab */}
            {activeTab === 'roles' && canManageRoles && (
                <div className="admin-section">
                    <div className="section-header">
                        <h3>Role Management</h3>
                        <button
                            className="btn btn-primary"
                            onClick={() => setIsAddRoleModalOpen(true)}
                            hidden={!canAddRoles}
                        >
                            <Plus size={18} />
                            Add Role
                        </button>
                    </div>

                    <div className="roles-grid">
                        {roles.map((role) => (
                            <div key={role.id} className="role-card card">
                                <div className="role-card-header">
                                    <Shield size={24} className={`role-icon role-${role.name.toLowerCase()}`} />
                                    <div className="role-info">
                                        <h4>{role.name}</h4>
                                        <span className="role-id">ID: {role.id}</span>
                                    </div>
                                </div>
                                <div className="role-description">
                                    {role.name === 'Admin' && 'Has all system privileges'}
                                    {role.name === 'Manager' && 'Team and OKR management'}
                                    {role.name === 'User' && 'Can manage own OKRs'}
                                    {!['Admin', 'Manager', 'User'].includes(role.name) && 'Custom role'}
                                </div>
                                <div className="role-permissions-preview">
                                    <small>{role.permissions ? role.permissions.length : 0} permissions</small>
                                </div>
                                <div className="role-actions">
                                    <button
                                        className="btn btn-sm btn-ghost"
                                        title="Edit permissions"
                                        onClick={() => handleEditRole(role)}
                                        hidden={!canEditRoles}
                                    >
                                        <Edit2 size={14} />
                                        Edit
                                    </button>
                                    <button
                                        className="btn btn-sm btn-ghost btn-danger"
                                        title={isSystemRole(role) ? `${role.name} sistem rolü silinemez` : 'Delete'}
                                        onClick={() => handleDeleteRole(role.id)}
                                        hidden={!canDeleteRoles}
                                        disabled={isSystemRole(role)}
                                    >
                                        <Trash2 size={14} />
                                        Delete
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
                        <h3>Department Management</h3>
                        <button
                            className="btn btn-primary"
                            onClick={() => setIsAddDeptModalOpen(true)}
                            hidden={!canAddDepartments}
                        >
                            <Plus size={18} />
                            Add Department
                        </button>
                    </div>

                    <div className="table-container card">
                        <table className="admin-table">
                            <thead>
                                <tr>
                                    <th>ID</th>
                                    <th>Name</th>
                                    <th>Actions</th>
                                </tr>
                            </thead>
                            <tbody>
                                {departments.map((dept) => (
                                    <tr key={dept.id}>
                                        <td>{dept.id}</td>
                                        <td><strong>{dept.name}</strong></td>
                                        <td>
                                            <div className="admin-user-actions">
                                                <button
                                                    className="btn btn-sm btn-ghost"
                                                    title="Edit"
                                                    onClick={() => handleEditDepartment(dept)}
                                                    hidden={!canEditDepartments}
                                                >
                                                    <Edit2 size={16} />
                                                    <span>Edit</span>
                                                </button>
                                                <button
                                                    className="btn btn-sm btn-ghost btn-danger"
                                                    title="Delete"
                                                    onClick={() => handleDeleteDepartment(dept.id)}
                                                    hidden={!canDeleteDepartments}
                                                >
                                                    <Trash2 size={16} />
                                                    <span>Delete</span>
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
                        <h3>Period Management</h3>
                        <button
                            className="btn btn-primary"
                            onClick={() => setIsAddPeriodModalOpen(true)}
                            hidden={!canAddPeriods}
                        >
                            <Plus size={18} />
                            Add Period
                        </button>
                    </div>

                    <div className="table-container card">
                        <table className="admin-table">
                            <thead>
                                <tr>
                                    <th>Name</th>
                                    <th>Start</th>
                                    <th>End</th>
                                    <th>Status</th>
                                    <th>Actions</th>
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
                                                <span className="status-badge active">Current</span>
                                            ) : period.isClosed ? (
                                                <span className="status-badge inactive">Closed</span>
                                            ) : (
                                                <span className="status-badge">Open</span>
                                            )}
                                        </td>
                                        <td>
                                            <div className="admin-user-actions">
                                                {!period.isCurrent && (
                                                    <button
                                                        className="btn btn-sm btn-ghost"
                                                        title="Make this the current period"
                                                        onClick={() => handleSetCurrentPeriod(period.id)}
                                                        hidden={!canEditPeriods}
                                                    >
                                                        <CalendarCheck size={16} />
                                                        <span>Set current</span>
                                                    </button>
                                                )}
                                                {!period.isCurrent && (
                                                    <button
                                                        className="btn btn-sm btn-ghost"
                                                        title={period.isClosed
                                                            ? 'Reopen this period for editing'
                                                            : 'Close this period to further changes'}
                                                        onClick={() => handleTogglePeriodClosed(period)}
                                                        hidden={!canEditPeriods}
                                                    >
                                                        {period.isClosed ? <LockOpen size={16} /> : <Lock size={16} />}
                                                        <span>{period.isClosed ? 'Reopen' : 'Close'}</span>
                                                    </button>
                                                )}
                                                <button
                                                    className="btn btn-sm btn-ghost"
                                                    title="Edit"
                                                    onClick={() => handleEditPeriod(period)}
                                                    hidden={!canEditPeriods}
                                                >
                                                    <Edit2 size={16} />
                                                    <span>Edit</span>
                                                </button>
                                                <button
                                                    className="btn btn-sm btn-ghost btn-danger"
                                                    title="Delete"
                                                    onClick={() => handleDeletePeriod(period)}
                                                    hidden={!canDeletePeriods}
                                                    disabled={period.isCurrent}
                                                >
                                                    <Trash2 size={16} />
                                                    <span>Delete</span>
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
                        <h3>Audit Log</h3>
                        <div className="section-header-actions">
                            <select
                                className="form-input audit-action-filter"
                                value={auditAction}
                                onChange={(e) => changeAuditAction(e.target.value)}
                            >
                                <option value="">All actions</option>
                                {AUDIT_ACTIONS.map((action) => (
                                    <option key={action} value={action}>{action}</option>
                                ))}
                            </select>
                            <label className="search-box">
                                <Search size={16} />
                                <input
                                    type="search"
                                    className="search-input"
                                    placeholder="Search actor or summary"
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
                                    <th>When</th>
                                    <th>Who</th>
                                    <th>Action</th>
                                    <th>What happened</th>
                                </tr>
                            </thead>
                            <tbody>
                                {auditLogs.map((entry) => (
                                    <tr key={entry.id}>
                                        <td className="audit-when">
                                            {new Date(entry.createdDate).toLocaleString()}
                                        </td>
                                        <td>{entry.actorEmail || 'System'}</td>
                                        <td><span className="audit-action">{entry.actionName}</span></td>
                                        <td>{entry.summary}</td>
                                    </tr>
                                ))}
                                {auditLogs.length === 0 && (
                                    <tr>
                                        <td colSpan={4} className="audit-empty">Nothing recorded yet.</td>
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
                                Previous
                            </button>
                            <span className="pager-status">
                                Page {auditPage} of {auditPaging.totalPages} &middot; {auditPaging.totalCount} entries
                            </span>
                            <button
                                className="btn btn-sm btn-ghost"
                                onClick={() => setAuditPage((page) => Math.min(page + 1, auditPaging.totalPages))}
                                disabled={auditPage >= auditPaging.totalPages}
                            >
                                Next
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
                            <h2>Add Period</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsAddPeriodModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleAddPeriod}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">Name</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        placeholder="2026-Q3"
                                        value={newPeriod.name}
                                        onChange={(e) => setNewPeriod({ ...newPeriod, name: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-row">
                                    <div className="form-group">
                                        <label className="form-label">Start</label>
                                        <input
                                            type="date"
                                            className="form-input"
                                            value={newPeriod.startDate}
                                            onChange={(e) => setNewPeriod({ ...newPeriod, startDate: e.target.value })}
                                            required
                                        />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label">End</label>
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
                                    <span>Make this the current period</span>
                                </label>
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsAddPeriodModalOpen(false)}
                                >
                                    Cancel
                                </button>
                                <button type="submit" className="btn btn-primary" disabled={submitting}>
                                    {submitting ? 'Saving...' : 'Create Period'}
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
                            <h2>Edit Period</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsEditPeriodModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleUpdatePeriod}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">Name</label>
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
                                        <label className="form-label">Start</label>
                                        <input
                                            type="date"
                                            className="form-input"
                                            value={editingPeriod.startDate}
                                            onChange={(e) => setEditingPeriod({ ...editingPeriod, startDate: e.target.value })}
                                            required
                                        />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label">End</label>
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
                                    Cancel
                                </button>
                                <button type="submit" className="btn btn-primary" disabled={submitting}>
                                    {submitting ? 'Saving...' : 'Save Changes'}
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
                            <h2>Temporary Password</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setResetResult(null)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <div className="modal-body">
                            <p className="form-hint">
                                Give this to {resetResult.name} ({resetResult.email}). They will be
                                asked to choose their own password before they can do anything else.
                            </p>
                            <div className="temporary-password">
                                <code>{resetResult.temporaryPassword}</code>
                                <button
                                    className="btn btn-sm btn-ghost"
                                    title="Copy"
                                    onClick={() => navigator.clipboard?.writeText(resetResult.temporaryPassword)}
                                >
                                    <Copy size={16} />
                                    Copy
                                </button>
                            </div>
                            <p className="form-hint">
                                It is shown once. The API stores only its hash and cannot repeat it -
                                reset again if it is lost.
                            </p>
                        </div>
                        <div className="modal-footer">
                            <button className="btn btn-primary" onClick={() => setResetResult(null)}>
                                Done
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
                            <h2>Add New User</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsAddUserModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleAddUser}>
                            <div className="modal-body">
                                <div className="form-row">
                                    <div className="form-group">
                                        <label className="form-label">First Name</label>
                                        <input
                                            type="text"
                                            className="form-input"
                                            placeholder="Enter first name"
                                            value={newUser.firstName}
                                            onChange={(e) => setNewUser({ ...newUser, firstName: e.target.value })}
                                            required
                                        />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label">Last Name</label>
                                        <input
                                            type="text"
                                            className="form-input"
                                            placeholder="Enter last name"
                                            value={newUser.lastName}
                                            onChange={(e) => setNewUser({ ...newUser, lastName: e.target.value })}
                                            required
                                        />
                                    </div>
                                </div>
                                <div className="form-group">
                                    <label className="form-label">Email Address</label>
                                    <input
                                        type="email"
                                        className="form-input"
                                        placeholder="Enter email address"
                                        value={newUser.emailAddress}
                                        onChange={(e) => setNewUser({ ...newUser, emailAddress: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-group">
                                    <label className="form-label">Password</label>
                                    <input
                                        type="password"
                                        className="form-input"
                                        placeholder="Enter password"
                                        value={newUser.password}
                                        onChange={(e) => setNewUser({ ...newUser, password: e.target.value })}
                                        required
                                        minLength={6}
                                    />
                                </div>
                                <div className="form-group">
                                    <label className="form-label">Department</label>
                                    <select
                                        className="form-input"
                                        value={newUser.departmentID || ''}
                                        onChange={(e) => setNewUser({ ...newUser, departmentID: e.target.value ? parseInt(e.target.value) : null })}
                                        required
                                    >
                                        <option value="">Select department</option>
                                        {departments.map((dept) => (
                                            <option key={dept.id} value={dept.id}>{dept.name}</option>
                                        ))}
                                    </select>
                                </div>
                                <div className="form-group">
                                    <label className="form-label">Role</label>
                                    <select
                                        className="form-input"
                                        value={newUser.roleId || ''}
                                        onChange={(e) => setNewUser({ ...newUser, roleId: parseInt(e.target.value) })}
                                    >
                                        {getAssignableRoles().map((role) => (
                                            <option key={role.id} value={role.id}>{role.name}</option>
                                        ))}
                                    </select>
                                    <span className="form-hint">Note: Admin role cannot be assigned (only 1 admin allowed)</span>
                                </div>
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsAddUserModalOpen(false)}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    {submitting ? 'Creating...' : 'Create User'}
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
                            <h2>Edit User</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsEditUserModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleSaveUser}>
                            <div className="modal-body">
                                <div className="form-row">
                                    <div className="form-group">
                                        <label className="form-label">First Name</label>
                                        <input
                                            type="text"
                                            className="form-input"
                                            value={editingUser.firstName}
                                            onChange={(e) => setEditingUser({ ...editingUser, firstName: e.target.value })}
                                            required
                                        />
                                    </div>
                                    <div className="form-group">
                                        <label className="form-label">Last Name</label>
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
                                    <label className="form-label">Email Address</label>
                                    <input
                                        type="email"
                                        className="form-input"
                                        value={editingUser.emailAddress}
                                        onChange={(e) => setEditingUser({ ...editingUser, emailAddress: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-group">
                                    <label className="form-label">Department</label>
                                    <select
                                        className="form-input"
                                        value={editingUser.departmentID || ''}
                                        onChange={(e) => setEditingUser({ ...editingUser, departmentID: e.target.value ? parseInt(e.target.value) : null })}
                                    >
                                        <option value="">Select department</option>
                                        {departments.map((dept) => (
                                            <option key={dept.id} value={dept.id}>{dept.name}</option>
                                        ))}
                                    </select>
                                </div>

                                <div className="user-edit-info" style={{ marginBottom: '0.5rem', padding: '0.5rem', background: 'rgba(255,255,255,0.05)', borderRadius: '6px' }}>
                                    <small style={{ color: 'var(--text-secondary)' }}>User ID: {editingUser.id}</small>
                                </div>

                                <div className="form-group">
                                    <label className="form-label">Role</label>
                                    <select
                                        className="form-input"
                                        value={editingUser.roleId}
                                        onChange={(e) => setEditingUser({ ...editingUser, roleId: parseInt(e.target.value) })}
                                    >
                                        {getAssignableRoles().map((role) => (
                                            <option key={role.id} value={role.id}>{role.name}</option>
                                        ))}
                                    </select>
                                </div>

                                <div className="form-group">
                                    <label className="form-label">Status</label>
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
                                            {editingUser.isActive ? 'Active' : 'Inactive'}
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
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    <Save size={16} />
                                    {submitting ? 'Saving...' : 'Save'}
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
                            <h2>Add New Role</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsAddRoleModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleAddRole}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">Role Name</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        placeholder="Enter role name"
                                        value={newRole.name}
                                        onChange={(e) => setNewRole({ ...newRole, name: e.target.value })}
                                        required
                                    />
                                    <span className="form-hint">Note: Cannot create role named 'Admin'</span>
                                </div>
                                <div className="form-group">
                                    <label className="form-label">Permissions</label>
                                    <div className="permissions-table-container">
                                        <table className="permissions-table">
                                            <thead>
                                                <tr>
                                                    <th>Module</th>
                                                    {['View', 'Add', 'Edit', 'Delete'].map(action => {
                                                        const IconComp = ACTION_ICONS[action];
                                                        return (
                                                            <th key={action} className="perm-action-header">
                                                                <IconComp size={14} />
                                                                <span>{action}</span>
                                                            </th>
                                                        );
                                                    })}
                                                </tr>
                                            </thead>
                                            <tbody>
                                                {PERMISSION_MODULES.map((mod) => (
                                                    <tr key={mod.id}>
                                                        <td className="perm-module-name">{mod.label}</td>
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
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    {submitting ? 'Creating...' : 'Create Role'}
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
                            <h2>Edit Role</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsEditRoleModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleSaveRole}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">Role Name</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        placeholder="Enter role name"
                                        value={editingRole.name}
                                        onChange={(e) => setEditingRole({ ...editingRole, name: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-group">
                                    <label className="form-label">Permissions</label>
                                    <div className="permissions-table-container">
                                        <table className="permissions-table">
                                            <thead>
                                                <tr>
                                                    <th>Module</th>
                                                    {['View', 'Add', 'Edit', 'Delete'].map(action => {
                                                        const IconComp = ACTION_ICONS[action];
                                                        return (
                                                            <th key={action} className="perm-action-header">
                                                                <IconComp size={14} />
                                                                <span>{action}</span>
                                                            </th>
                                                        );
                                                    })}
                                                </tr>
                                            </thead>
                                            <tbody>
                                                {PERMISSION_MODULES.map((mod) => (
                                                    <tr key={mod.id}>
                                                        <td className="perm-module-name">{mod.label}</td>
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
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    <Save size={16} />
                                    {submitting ? 'Saving...' : 'Save'}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {/* Add Department Modal */}
            {isAddDeptModalOpen && (
                <div className="modal-overlay" onClick={() => setIsAddDeptModalOpen(false)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>Add New Department</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsAddDeptModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleAddDepartment}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">Department Name</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        placeholder="Enter department name"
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
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    {submitting ? 'Creating...' : 'Create Department'}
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
                            <h2>Edit Department</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsEditDeptModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleSaveDepartment}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">Department Name</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        placeholder="Enter department name"
                                        value={editingDepartment.name}
                                        onChange={(e) => setEditingDepartment({ ...editingDepartment, name: e.target.value })}
                                        required
                                    />
                                </div>
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsEditDeptModalOpen(false)}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    <Save size={16} />
                                    {submitting ? 'Saving...' : 'Save'}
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
                            <h2>Confirm Delete</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setDeleteConfirm({ show: false, type: null, id: null, name: '' })}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <div className="modal-body">
                            <div style={{ textAlign: 'center', padding: '1rem 0' }}>
                                <AlertCircle size={48} style={{ color: 'var(--danger)', marginBottom: '1rem' }} />
                                <p style={{ fontSize: '1.1rem', marginBottom: '0.5rem' }}>
                                    Are you sure you want to delete {deleteConfirm.type === 'user' ? 'user' : 'role'} <strong>{deleteConfirm.name}</strong>?
                                </p>
                                <p style={{ color: 'var(--text-secondary)', fontSize: '0.9rem' }}>
                                    This action cannot be undone.
                                </p>
                            </div>
                        </div>
                        <div className="modal-footer">
                            <button
                                type="button"
                                className="btn btn-secondary"
                                onClick={() => setDeleteConfirm({ show: false, type: null, id: null, name: '' })}
                            >
                                Cancel
                            </button>
                            <button
                                type="button"
                                className="btn btn-primary"
                                style={{ background: 'var(--danger)' }}
                                onClick={confirmDelete}
                            >
                                <Trash2 size={16} />
                                Delete
                            </button>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
};

export default AdminPanel;
