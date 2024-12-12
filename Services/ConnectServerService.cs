using GsHoangAnh.Api;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Services;
using GsHoangAnh.Api.Services.Helpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using System;
using System.DirectoryServices;
using System.DirectoryServices.Protocols;
using System.Net;
using System.Security.Cryptography.X509Certificates;

namespace GsHoangAnh.Api.Services
{
    public class ConnectServerService
    {
        string _ip = "172.25.60.29";
        string _port = "389";
        string _domainVi = "VNFPG";
        string _domainTw = "TWFPG";
        public bool CheckUser(string username, string password)
        {
            var domain = username.Substring(0, 1).ToUpper() == "N" ? _domainTw : _domainVi;

            username = domain + "\\" + username;

            string str = _ip + ":" + _port;
            DirectoryEntry directoryEntry = new DirectoryEntry("LDAP://" + str, username, password, AuthenticationTypes.Delegation);
            try
            {
                directoryEntry.RefreshCache();
                object nativeObject = directoryEntry.NativeObject;
                DirectorySearcher directorySearcher = new DirectorySearcher(directoryEntry);
                directorySearcher.Filter = "(SAMAccountName=" + username + ")";
                directorySearcher.PropertiesToLoad.Add("cn");
                SearchResult searchResult = directorySearcher.FindOne();//如果帳號錯會Exception

                directoryEntry.Close();
                return true;
            }
            catch (DirectoryException ex)
            {
                var mess = ex.Message;
            }
            catch (Exception ex)
            {
                var mess = ex.Message;
            }
            //
            directoryEntry.Close();
            return false;

        }

    }
}